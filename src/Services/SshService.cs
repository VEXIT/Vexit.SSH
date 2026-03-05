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
            return Result.Failure($"SSH connection failed: {ex.Message}", FailureCodes.SSH_CONNECTION_FAILED);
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
                return Result.Failure($"Host '{host.Alias}': IP address is required but not found in SSH config.", FailureCodes.SSH_INVALID_PARAMETERS);
            }
            if (string.IsNullOrWhiteSpace(host.Username))
            {
                return Result.Failure($"Host '{host.Alias}': Username is required but not found in SSH config.", FailureCodes.SSH_INVALID_PARAMETERS);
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
                    return Result.Failure($"Host '{host.Alias}': No identity file found in SSH config and no default identity files (id_ed25519, id_rsa) exist in {SshInfo.SshDirPath}.", FailureCodes.SSH_KEY_GENERATION_FAILED);
                }
                identityFile = foundDefault;
            }

            // Final validation: ensure the identity file exists
            if (!File.Exists(identityFile))
            {
                return Result.Failure($"Host '{host.Alias}': Identity file '{identityFile}' does not exist.", FailureCodes.SSH_KEY_GENERATION_FAILED);
            }

            _client = new SshClient(host.IP, host.Port, host.Username, new PrivateKeyFile(identityFile));
            await _client.ConnectAsync(token);
            return Result.Ok();
        }
        catch (Exception ex)
        {
            var hostnameHint = string.IsNullOrWhiteSpace(host.IP) ? "" : $" HostName in config is '{host.IP}'.";
            return Result.Failure($"SSH connection to '{host.Alias}' failed: {ex.Message}.{hostnameHint} Check {SshInfo.ConfigFilePath}.", FailureCodes.SSH_CONNECTION_FAILED);
        }
    }

    /// <inheritdoc />
    public async Task<SshCommandResult> ExecuteAsync(string command, CancellationToken token = default)
    {
        if (_client == null || !_client.IsConnected)
        {
            throw new InvalidOperationException("SSH client is not connected. Call Connect first.");
        }

        using var cmd = _client.CreateCommand(command);
        await cmd.ExecuteAsync(token);
        return new SshCommandResult(cmd.ExitStatus ?? 0, cmd.Result, cmd.Error);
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

        // Start command asynchronously
        var asyncResult = cmd.BeginExecute();

        var outTask = PumpAsync(cmd.OutputStream, onOutput, stdout);
        var errTask = PumpAsync(cmd.ExtendedOutputStream, onError, stderr);

        await Task.Run(() => cmd.EndExecute(asyncResult), token);
        await Task.WhenAll(outTask, errTask);

        return new SshCommandResult(cmd.ExitStatus ?? 0, stdout.ToString(), stderr.ToString());
    }

    /// <inheritdoc />
    public Task<SshCommandResult> ExecuteStreamingAsync(string command, bool streamToConsole, CancellationToken token = default)
    {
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
        if (_client != null && _client.IsConnected)
        {
            _client.Disconnect();
        }
        _client = null;
    }

    /// <summary>
    /// Disconnects and releases the SSH connection. Safe to call multiple times.
    /// </summary>
    public void Dispose()
    {
        Disconnect();
    }

}
