/*************************************************************
 *
 *  Copyright    : © VEXIT 2026, www.vexit.com
 *  Author       : Vex Tatarevic
 *  Date Created : 2026-02-24 - SSH transfer service implementation
 *  Date Updated : 2026-02-25 | Vex | Added upload-to-stdin: stream a local file into a remote command's stdin (used by server restore to pipe backup tar into remote tar -xzf). Fixed download to drain stdout/stderr before ending the command so no output is lost.
 *                 2026-05-11 | Vex | Added UploadFileScpAsync to upload a local file to a remote path via SCP.
 *                 2026-09-07 | Vex | Switched ScpClient to IRemotePathTransformation constructor for SSH.NET 2026.0.0
 *
 *************************************************************/

using System.Text;
using Renci.SshNet;
using Vexit.Common.Extensions.StringExtensions;
using Vexit.SSH.Models;

namespace Vexit.SSH.Services;

/// <summary>
/// Binary-safe streaming transfer service over an active SSH connection.
/// </summary>
public class SshTransferService : ISshTransferService
{
    private const int StreamBufferSize = 81920;
    private readonly SshService _sshService;

    public SshTransferService(SshService sshService)
    {
        _sshService = sshService;
    }

    public async Task<SshCommandResult> DownloadStreamToFileAsync(string command, string localFilePath, CancellationToken token = default)
    {
        var client = _sshService.GetConnectedClientOrThrow();
      
        command = command.ToUnixLineEndings();

        var localDir = Path.GetDirectoryName(localFilePath);
        if (!string.IsNullOrWhiteSpace(localDir))
        {
            Directory.CreateDirectory(localDir);
        }

        using var cmd = client.CreateCommand(command);
        var stderr = new StringBuilder();

        await using var fileStream = new FileStream(
            localFilePath,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            StreamBufferSize,
            useAsync: true);

        var asyncResult = cmd.BeginExecute();

        var copyTask = PumpToStreamAsync(cmd.OutputStream, fileStream, token);
        var errTask = PumpToStringAsync(cmd.ExtendedOutputStream, stderr, token);

        await Task.WhenAll(copyTask, errTask);
        await Task.Run(() => cmd.EndExecute(asyncResult), token);

        return new SshCommandResult(
            cmd.ExitStatus ?? 0,
            $"Stream downloaded to '{localFilePath}'",
            stderr.ToString());
    }

    /// <inheritdoc/>
    public async Task<SshCommandResult> UploadFileScpAsync(string localFilePath, string remoteFilePath, CancellationToken token = default)
    {
        if (!File.Exists(localFilePath))
            return new SshCommandResult(1, string.Empty, $"Local file not found: {localFilePath}");

        var sshClient = _sshService.GetConnectedClientOrThrow();
        using var scpClient = new ScpClient(sshClient.ConnectionInfo, RemotePathTransformation.ShellQuote);

        try
        {
            await scpClient.ConnectAsync(token);

            await using var fileStream = new FileStream(
                localFilePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                StreamBufferSize,
                useAsync: true);

            // Upload is synchronous in SSH.NET — wrap in Task.Run for async surface
            await Task.Run(() => scpClient.Upload(fileStream, remoteFilePath), token);

            return new SshCommandResult(0, $"File uploaded via SCP to '{remoteFilePath}'", string.Empty);
        }
        catch (Exception ex)
        {
            return new SshCommandResult(1, string.Empty, $"SCP upload failed: {ex.Message}");
        }
        finally
        {
            if (scpClient.IsConnected)
                scpClient.Disconnect();
        }
    }

    /// <inheritdoc/>
    public async Task<SshCommandResult> UploadFileAsStdinAsync(string command, string localFilePath, CancellationToken token = default)
    {
        var client = _sshService.GetConnectedClientOrThrow();

        command = command.ToUnixLineEndings();

        if (!File.Exists(localFilePath))
        {
            return new SshCommandResult(1, string.Empty, $"Local file not found: {localFilePath}");
        }

        using var cmd = client.CreateCommand(command);
        var stderr = new StringBuilder();

        var asyncResult = cmd.BeginExecute();

        // Stream local file to remote command stdin and capture stderr in parallel
        await Task.WhenAll(
            StreamFileToStdinAsync(cmd, localFilePath, token),
            PumpToStringAsync(cmd.ExtendedOutputStream, stderr, token));

        await Task.Run(() => cmd.EndExecute(asyncResult), token);

        return new SshCommandResult(
            cmd.ExitStatus ?? 0,
            $"Uploaded and streamed to remote command from '{localFilePath}'",
            stderr.ToString());
    }

    /// <summary>
    /// Writes the contents of the local file to the command's stdin and closes the stream (sends EOF). <br/>
    /// Uses SSH.NET's CreateInputStream() (2024.0.0+).
    /// </summary>
    private static async Task StreamFileToStdinAsync(SshCommand cmd, string localFilePath, CancellationToken token)
    {
        using var inputStream = cmd.CreateInputStream();
        if (inputStream == null)
            return;

        await using var fileStream = new FileStream(
            localFilePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            StreamBufferSize,
            useAsync: true);

        await fileStream.CopyToAsync(inputStream, StreamBufferSize, token);
        await inputStream.FlushAsync(token);
    }

    private static async Task PumpToStreamAsync(Stream source, Stream destination, CancellationToken token)
    {
        var buffer = new byte[StreamBufferSize];
        while (true)
        {
            token.ThrowIfCancellationRequested();
            var read = await source.ReadAsync(buffer, 0, buffer.Length, token);
            if (read <= 0)
            {
                break;
            }
            await destination.WriteAsync(buffer, 0, read, token);
        }
        await destination.FlushAsync(token);
    }

    private static async Task PumpToStringAsync(Stream source, StringBuilder sink, CancellationToken token)
    {
        var buffer = new byte[4096];
        while (true)
        {
            token.ThrowIfCancellationRequested();
            var read = await source.ReadAsync(buffer, 0, buffer.Length, token);
            if (read <= 0)
            {
                break;
            }
            sink.Append(Encoding.UTF8.GetString(buffer, 0, read));
        }
    }
}
