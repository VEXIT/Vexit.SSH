/*************************************************************
 *
 *  Copyright    : © VEXIT 2025, www.vexit.com
 *  Author       : Vex Tatarevic
 *  Date Created : 2025-12-17 - SSH service implementation
 *  Date Updated : 2026-01-12 | Vex | Added ExecuteStreamingAsync which take onOutput and onError callbacks to handle stdout and stderr streams.
 *                 2026-02-26 | Vex | Added ExecuteStreamingAsync overload that writes to console and doesnt take callbacks
 *************************************************************/

using Renci.SshNet;
using System.Text;
using Vexit.Common.BaseClasses;
using Vexit.Common.Extensions.StringExtensions;
using Vexit.Common.Models;
using Vexit.SSH.Constants;
using Vexit.SSH.Models;
using Vexit.SSH.Utils;

namespace Vexit.SSH.Services;

/// <summary>
/// SSH client implementation. Connects via password or key-based auth and executes commands. <br/>
/// Streams can be consumed via callbacks or written to the console with the streamToConsole overload.
/// </summary>
public class SshService : ServiceBase, ISshService, IDisposable
{
    private SshClient? _client;
    private readonly SemaphoreSlim _commandLock = new(1, 1);

    /// <inheritdoc />
    public async Task<Result> Connect(string user, string password, string ip, int port = 22, CancellationToken token = default)
    {
        try
        {
            if (_client != null && _client.IsConnected)
            {
                Disconnect();
            }
            _client = new SshClient(ip, port, user, password);
            await _client.ConnectAsync(token);
            return Result.Ok();
        }
        catch (Exception ex)
        {
            return Result.Failure(
                failureCode: FailureCodes.SSH_CONNECTION_FAILED,
                failureMessage: $"SSH connection failed: {ex.Message}");
        }
    }

    /// <inheritdoc />
    public async Task<Result> Connect(SshConfigHost host, CancellationToken token = default)
    {
        try
        {
            if (_client != null && _client.IsConnected)
            {
                Disconnect();
            }

            // Validate required fields
            if (string.IsNullOrWhiteSpace(host.IP))
            {
                return Result.Failure(
                    failureCode: FailureCodes.SSH_INVALID_PARAMETERS,
                    failureMessage: $"Host '{host.Alias}': IP address is required but not found in SSH config.");
            }
            if (string.IsNullOrWhiteSpace(host.Username))
            {
                return Result.Failure(
                    failureCode: FailureCodes.SSH_INVALID_PARAMETERS,
                    failureMessage: $"Host '{host.Alias}': Username is required but not found in SSH config.");
            }

            // Determine identity file: use host-specific if set, otherwise check defaults
            string identityFile;
            if (!string.IsNullOrWhiteSpace(host.IdentityFile))
            {
                // Use the host-specific identity file
                identityFile = host.IdentityFile.Replace("~", Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
            }
            else
            {
                // Check for default identity files (id_ed25519, id_rsa)
                var defaultPaths = SshInfoUtil.GetDefaultIdentityFilePaths();
                var foundDefault = defaultPaths.FirstOrDefault(File.Exists);
                if (foundDefault == null)
                {
                    return Result.Failure(
                        failureCode: FailureCodes.SSH_KEY_GENERATION_FAILED,
                        failureMessage: $"Host '{host.Alias}': No identity file found in SSH config and no default identity files (id_ed25519, id_rsa) exist in {SshInfo.SshDirPath}.");
                }
                identityFile = foundDefault;
            }

            // Final validation: ensure the identity file exists
            if (!File.Exists(identityFile))
            {
                return Result.Failure(
                    failureCode: FailureCodes.SSH_KEY_GENERATION_FAILED,
                    failureMessage: $"Host '{host.Alias}': Identity file '{identityFile}' does not exist.");
            }

            _client = new SshClient(host.IP, host.Port, host.Username, new PrivateKeyFile(identityFile));
            await _client.ConnectAsync(token);
            return Result.Ok();
        }
        catch (Exception ex)
        {
            var hostnameHint = string.IsNullOrWhiteSpace(host.IP) ? "" : $" HostName in config is '{host.IP}'.";
            return Result.Failure(
                failureCode: FailureCodes.SSH_CONNECTION_FAILED,
                failureMessage: $"SSH connection to '{host.Alias}' failed: {ex.Message}.{hostnameHint} Check {SshInfo.ConfigFilePath}.");
        }
    }

    /// <inheritdoc />
    public async Task<SshCommandResult> ExecuteAsync(string command, CancellationToken token = default)
    {
        if (_client == null || !_client.IsConnected)
        {
            throw new InvalidOperationException("SSH client is not connected. Call Connect first.");
        }

        command = command.ToUnixLineEndings();

        await _commandLock.WaitAsync(token);
        try
        {
            using var cmd = _client.CreateCommand(command);
            await cmd.ExecuteAsync(token);
            return new SshCommandResult(cmd.ExitStatus ?? 0, cmd.Result, cmd.Error);
        }
        finally
        {
            _commandLock.Release();
        }
    }

    /// <summary>
    /// Runs a command using a stability-first execution path for problematic environments.
    /// </summary>
    /// <remarks>
    /// Why this method is called "ExecuteStableAsync":
    /// - "Stable" communicates intent: reliability under known SSH.NET contention edge cases.
    /// - "Async" keeps the same awaitable surface as other service methods.
    ///
    /// Why we added this method:
    /// - Certain long setup flows execute many SSH commands back-to-back and can intermittently
    ///   hit stream contention failures in SSH.NET when using the standard async command path.
    /// - We must preserve the semantic contract of ExecuteAsync (truly async execution) so existing
    ///   callers are not surprised by hidden behavior changes.
    /// - This method provides an explicit opt-in for callsites that value robustness first.
    ///
    /// Important implementation detail:
    /// - Even though this method is awaitable (Task-based), it is not true async network I/O.
    /// - Internally it calls synchronous SSH.NET command execution (cmd.Execute) and wraps it in Task.Run.
    /// - This is intentional: the synchronous path has proven more stable in specific contention scenarios.
    ///
    /// What this method does:
    /// - Acquires the same command lock used by other command methods (single command at a time per client).
    /// - Executes SSH command synchronously (cmd.Execute) inside Task.Run to remain awaitable.
    /// - Returns the same SshCommandResult shape (exit code, stdout, stderr).
    ///
    /// When to use:
    /// - Use ExecuteAsync by default.
    /// - Use ExecuteStableAsync only in known-problematic flows that have reproduced
    ///   "The stream is currently in use by a previous operation on the stream."
    /// - Avoid making this the default for all callsites; synchronous execution can reduce scalability
    ///   compared to true async command execution under high concurrency.
    ///
    /// Goal:
    /// - Keep behavior explicit at callsites and avoid global regressions from changing ExecuteAsync.
    /// </remarks>
    /// <inheritdoc />
    public async Task<SshCommandResult> ExecuteStableAsync(string command, CancellationToken token = default)
    {
        if (_client == null || !_client.IsConnected)
        {
            throw new InvalidOperationException("SSH client is not connected. Call Connect first.");
        }

        command = command.ToUnixLineEndings();

        await _commandLock.WaitAsync(token);
        try
        {
            // Execute synchronous SSH.NET command inside Task.Run so it remains awaitable
            // but uses the more stable synchronous path under the hood.
            return await Task.Run(() =>
            {
                using var cmd = _client.CreateCommand(command);
                cmd.Execute();
                return new SshCommandResult(cmd.ExitStatus ?? 0, cmd.Result, cmd.Error);
            }, token);
        }
        finally
        {
            // ADD THIS: Yield control to let SSH.NET finish channel cleanup
            // before the next thread can grab the Semaphore.
            await Task.Yield();
            _commandLock.Release();
        }
    }


    /// <inheritdoc />
    public async Task<SshCommandResult> ExecuteStreamingAsync(
        string command,
        Action<string>? onOutput = null,
        Action<string>? onError = null,
        CancellationToken token = default)
    {
        if (_client == null || !_client.IsConnected)
        {
            throw new InvalidOperationException("SSH client is not connected. Call Connect first.");
        }

        command = command.ToUnixLineEndings();

        await _commandLock.WaitAsync(token);
        try
        {
            using var cmd = _client.CreateCommand(command);

            var stdout = new StringBuilder();
            var stderr = new StringBuilder();

            // SSH.NET streams are byte-based. We decode as UTF-8 and push lines/chunks to callbacks.
            async Task PumpAsync(Stream stream, Action<string>? callback, StringBuilder sink)
            {
                var buf = new byte[4096];
                var carry = new StringBuilder();

                while (true)
                {
                    token.ThrowIfCancellationRequested();

                    int read = await stream.ReadAsync(buf, 0, buf.Length, token);
                    if (read <= 0)
                    {
                        break;
                    }

                    var text = Encoding.UTF8.GetString(buf, 0, read);
                    sink.Append(text);

                    // Normalize CR to LF so apt/dpkg progress updates don't get lost.
                    text = text.Replace("\r", "\n");

                    carry.Append(text);
                    string carryText = carry.ToString();
                    int lastNewline = carryText.LastIndexOf('\n');

                    if (lastNewline >= 0)
                    {
                        var completed = carryText[..(lastNewline + 1)];
                        var remainder = carryText[(lastNewline + 1)..];
                        carry.Clear();
                        carry.Append(remainder);

                        if (callback != null)
                        {
                            foreach (var line in completed.Split('\n', StringSplitOptions.RemoveEmptyEntries))
                            {
                                callback(line);
                            }
                        }
                    }
                    else if (callback != null)
                    {
                        // No newline yet; still emit chunk so callers can update "still alive" progress.
                        callback(carryText);
                        carry.Clear();
                    }
                }

                // Flush remaining
                if (callback != null && carry.Length > 0)
                {
                    callback(carry.ToString());
                }
            }

            // Start command asynchronously.
            // Important: avoid calling EndExecute while output pumps are still reading, otherwise
            // SSH.NET can throw "The stream is currently in use by a previous operation on the stream."
            var asyncResult = cmd.BeginExecute();

            // NOTE:
            // SSH.NET can throw "The stream is currently in use by a previous operation on the stream"
            // when output and extended output are read concurrently in some scenarios.
            // To keep streaming robust, read stdout live and collect stderr after completion.
            var outTask = PumpAsync(cmd.OutputStream, onOutput, stdout);

            // Wait for remote command completion first (without touching streams).
            await Task.Run(() => asyncResult.AsyncWaitHandle.WaitOne(), token);

            // Drain streamed stdout fully.
            await outTask;

            // Finalize command state and exit status.
            cmd.EndExecute(asyncResult);

            // Collect stderr after command completes (non-streaming fallback).
            var errText = cmd.Error ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(errText))
            {
                stderr.Append(errText);
                if (onError != null)
                {
                    foreach (var line in errText.Replace("\r", "\n").Split('\n', StringSplitOptions.RemoveEmptyEntries))
                    {
                        onError(line);
                    }
                }
            }

            return new SshCommandResult(cmd.ExitStatus ?? 0, stdout.ToString(), stderr.ToString());
        }
        finally
        {
            _commandLock.Release();
        }
    }

    /// <inheritdoc />
    public Task<SshCommandResult> ExecuteStreamingAsync(string command, bool streamToConsole, CancellationToken token = default)
    {
        command = command.ToUnixLineEndings();
        if (!streamToConsole)
        {
            return ExecuteAsync(command, token);
        }
        static void WriteToConsole(string line)
        {
            if (string.IsNullOrEmpty(line)) return;
            Console.Error.WriteLine(line);
        }
        return ExecuteStreamingAsync(command, WriteToConsole, WriteToConsole, token);
    }

    /// <summary>
    /// Returns the underlying SSH client for advanced use (e.g. transfer services). Throws if not connected.
    /// </summary>
    internal SshClient GetConnectedClientOrThrow()
    {
        if (_client == null || !_client.IsConnected)
        {
            throw new InvalidOperationException("SSH client is not connected. Call Connect first.");
        }
        return _client;
    }

    /// <inheritdoc />
    public void Disconnect()
    {
        // Prevent command execution while disconnecting client.
        _commandLock.Wait();
        try
        {
            if (_client != null && _client.IsConnected)
            {
                _client.Disconnect();
            }
            _client = null;
        }
        finally
        {
            _commandLock.Release();
        }
    }

    /// <summary>
    /// Disconnects and releases the SSH connection. Safe to call multiple times.
    /// </summary>
    public void Dispose()
    {
        Disconnect();
    }

}
