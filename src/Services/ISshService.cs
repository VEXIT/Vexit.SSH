/*************************************************************
 *
 *  Copyright    : © VEXIT 2025, www.vexit.com
 *  Author       : Vex Tatarevic
 *  Date Created : 2025-12-17 - SSH service interface
 *  Date Updated : 2026-02-26 - XML comments and ExecuteStreamingAsync(streamToConsole) overload
 *
 *************************************************************/

using Vexit.Common.Models;
using Vexit.SSH.Models;

namespace Vexit.SSH.Services;

/// <summary>
/// SSH client abstraction for connecting to remote hosts and executing commands. <br/>
/// Call Connect before Execute; call Disconnect when done or to switch hosts.
/// </summary>
public interface ISshService
{
    /// <summary>
    /// Connects to the remote host using username and password authentication. <br/>
    /// If already connected, disconnects first. Use this for initial setup (e.g. root login).
    /// </summary>
    /// <param name="user">Remote username.</param>
    /// <param name="password">Password for the user.</param>
    /// <param name="ip">Host IP address or hostname.</param>
    /// <param name="port">SSH port; default 22.</param>
    /// <param name="token">Cancellation token.</param>
    /// <returns>Success or failure with error message.</returns>
    Task<Result> Connect(string user, string password, string ip, int port = 22, CancellationToken token = default);

    /// <summary>
    /// Connects to the remote host using the given SSH config host (key-based auth). <br/>
    /// Resolves identity file from host config or default (id_ed25519, id_rsa). If already connected, disconnects first.
    /// </summary>
    /// <param name="host">Parsed SSH config host (alias, IP, port, user, identity file).</param>
    /// <param name="token">Cancellation token.</param>
    /// <returns>Success or failure with error message.</returns>
    Task<Result> Connect(SshConfigHost host, CancellationToken token = default);

    /// <summary>
    /// Runs a single command on the remote host and returns when it finishes. <br/>
    /// Output is buffered and returned in the result; nothing is streamed to the console.
    /// </summary>
    /// <param name="command">Shell command to run (e.g. "ls -la").</param>
    /// <param name="token">Cancellation token.</param>
    /// <returns>Exit code plus captured stdout and stderr.</returns>
    /// <exception cref="InvalidOperationException">Thrown if not connected.</exception>
    Task<SshCommandResult> ExecuteAsync(string command, CancellationToken token = default);

    /// <summary>
    /// Runs a single command on the remote host using the "stable" execution path. <br/>
    /// This method exists for environments where SSH.NET async command execution can intermittently
    /// fail with stream contention errors under long, command-heavy setup flows.
    /// </summary>
    /// <remarks>
    /// Why this exists:
    /// - We keep <see cref="ExecuteAsync"/> semantically true to its name and contract.
    /// - Some infrastructure flows prioritize reliability over maximal async throughput.
    /// - This method allows those callsites to opt-in explicitly without changing global behavior.
    ///
    /// Important implementation detail:
    /// - This method is awaitable but not true async I/O.
    /// - Under the hood it runs SSH.NET synchronous command execution (cmd.Execute)
    ///   wrapped in Task.Run.
    /// - That tradeoff is intentional for reliability in known-problematic flows.
    ///
    /// How to use it:
    /// - Prefer <see cref="ExecuteAsync"/> by default.
    /// - Use this method only for known-problematic paths that exhibit intermittent
    ///   "stream is currently in use by a previous operation on the stream" failures.
    /// - Avoid broad/global usage because synchronous execution can reduce scalability
    ///   versus true async I/O under high parallel command load.
    ///
    /// Design intent:
    /// - Be explicit at callsites about why this path is chosen.
    /// - Avoid surprising other consumers by silently altering ExecuteAsync behavior.
    /// </remarks>
    /// <param name="command">Shell command to run (e.g. "ls -la").</param>
    /// <param name="token">Cancellation token.</param>
    /// <returns>Exit code plus captured stdout and stderr.</returns>
    /// <exception cref="InvalidOperationException">Thrown if not connected.</exception>
    Task<SshCommandResult> ExecuteStableAsync(string command, CancellationToken token = default);

    /// <summary>
    /// Runs a command and streams stdout/stderr to the given callbacks as data arrives. <br/>
    /// Use this for long-running or interactive-looking commands where you want to show output in real time.
    /// </summary>
    /// <param name="command">Shell command to run.</param>
    /// <param name="onOutput">Called for each line/chunk of stdout; null to ignore.</param>
    /// <param name="onError">Called for each line/chunk of stderr; null to ignore.</param>
    /// <param name="token">Cancellation token.</param>
    /// <returns>Exit code plus full stdout and stderr (also accumulated in the result).</returns>
    /// <exception cref="InvalidOperationException">Thrown if not connected.</exception>
    Task<SshCommandResult> ExecuteStreamingAsync(
        string command,
        Action<string>? onOutput = null,
        Action<string>? onError = null,
        CancellationToken token = default);

    /// <summary>
    /// Runs a command and streams stdout and stderr to the console (stderr) in real time. <br/>
    /// Convenience overload when you only need "run and show output" without custom callbacks.
    /// </summary>
    /// <param name="command">Shell command to run.</param>
    /// <param name="streamToConsole">If true, stdout and stderr are written to Console.Error as they arrive; if false, no streaming (same as ExecuteAsync for output visibility).</param>
    /// <param name="token">Cancellation token.</param>
    /// <returns>Exit code plus full stdout and stderr.</returns>
    /// <exception cref="InvalidOperationException">Thrown if not connected.</exception>
    Task<SshCommandResult> ExecuteStreamingAsync(string command, bool streamToConsole, CancellationToken token = default);

    /// <summary>
    /// Disconnects from the remote host and releases the connection. Safe to call when not connected.
    /// </summary>
    void Disconnect();
}
