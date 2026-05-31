/*************************************************************
 *
 *  Copyright    : © VEXIT 2026, www.vexit.com
 *  Author       : Vex Tatarevic
 *  Date Created : 2026-02-24 - SSH transfer service interface
 *  Date Updated :
 *
 *************************************************************/

using Vexit.SSH.Models;

namespace Vexit.SSH.Services;

/// <summary>
/// Provides binary-safe transfer operations over an active SSH connection.
/// </summary>
public interface ISshTransferService
{
    /// <summary>
    /// Executes a remote command and streams its stdout directly into a local file.
    /// </summary>
    /// <param name="command">Remote shell command (e.g. tar command writing to stdout).</param>
    /// <param name="localFilePath">Absolute or relative local target file path.</param>
    /// <param name="token">Cancellation token.</param>
    /// <returns>
    /// Command result with remote exit code and captured stderr.
    /// Output contains an informational message with the local file path.
    /// </returns>
    Task<SshCommandResult> DownloadStreamToFileAsync(string command, string localFilePath, CancellationToken token = default);

    /// <summary>
    /// Uploads a local file to a remote path via SCP. Uses the same connected SSH session.
    /// Provides atomic writes and integrity checking compared to streaming via stdin.
    /// </summary>
    /// <param name="localFilePath">Absolute or relative local source file path.</param>
    /// <param name="remoteFilePath">Absolute remote destination path.</param>
    /// <param name="token">Cancellation token.</param>
    /// <returns>Command result with remote exit code and captured stderr.</returns>
    Task<SshCommandResult> UploadFileScpAsync(string localFilePath, string remoteFilePath, CancellationToken token = default);
    /// <param name="command">Remote shell command that reads from stdin (e.g. tar extraction).</param>
    /// <param name="localFilePath">Absolute or relative local source file path.</param>
    /// <param name="token">Cancellation token.</param>
    /// <returns>Command result with remote stdout/stderr and exit code.</returns>
    Task<SshCommandResult> UploadFileAsStdinAsync(string command, string localFilePath, CancellationToken token = default);
}
