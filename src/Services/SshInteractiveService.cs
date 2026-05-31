/*************************************************************
 *
 *  Copyright    : © VEXIT 2026, www.vexit.com
 *  Author       : Vex Tatarevic
 *  Date Created : 2026-02-27 - SSH interactive service implementation
 *  Date Updated :
 *
 *************************************************************/


using Renci.SshNet;

namespace Vexit.SSH.Services;


/// <summary>
/// Interactive SSH service implementation.
/// </summary>
public class SshInteractiveService : ISshInteractiveService
{
    private readonly SshClient _client;

    public SshInteractiveService(SshClient client) => _client = client;

    /// <inheritdoc />
    public async Task RunInteractiveAsync(string command, CancellationToken token = default)
    {
        // 80x24 is the standard legacy terminal size
        using var stream = _client.CreateShellStream("xterm", 80, 24, 800, 600, 1024);

        // IMPORTANT: Do not normalize line endings here, because:
        /* 
          CreateShellStream method establishes an interactive terminal session, where data is sent and received in real-time, mimicking a user typing into a terminal. The remote shell expects input according to its own terminal settings. Converting \r to \n (which is what ToUnixLineEndings does) would break the protocol because:          
          Enter key presses are handled correctly: Your code already converts ConsoleKey.Enter to "\n". On Unix-like systems, the terminal driver automatically converts the incoming line feed (\n) into the correct line-ending sequence for the system (which is just \n). 
          Unnecessary and potentially harmful: The remote server's terminal (PTY) is responsible for interpreting line endings. Pre-converting them on the client side is redundant and could interfere with the terminal's expected input format, especially if the remote system has specific line discipline settings. 
          The normalization is crucial for non-interactive command execution (like scripts or CreateCommand) where the entire command string is sent at once and must have the correct format. For interactive streams, trust the terminal emulation. 
        */
        stream.WriteLine(command);

        var readTask = Task.Run(async () =>
        {
            while (_client.IsConnected && !token.IsCancellationRequested)
            {
                var text = stream.Read(); // Non-blocking read from SSH.NET
                if (!string.IsNullOrEmpty(text)) Console.Write(text);
                await Task.Delay(10, token);
            }
        });

        var writeTask = Task.Run(async () =>
        {
            while (_client.IsConnected && !token.IsCancellationRequested)
            {
                if (Console.KeyAvailable)
                {
                    var key = Console.ReadKey(true);
                    stream.Write(key.Key == ConsoleKey.Enter ? "\n" : key.KeyChar.ToString());
                }
                await Task.Delay(10, token);
            }
        });

        await Task.WhenAny(readTask, writeTask);
    }



    /*  EXAMPLE CODE - TODO examine above method and this method and build up the best version
    
    public async Task<SshCommandResult> ExecuteInteractiveAsync(string command, CancellationToken token = default)
{
    var client = GetConnectedClientOrThrow();

    // Create a ShellStream with terminal dimensions
    using var stream = client.CreateShellStream("xterm", 80, 24, 800, 600, 1024);
    var output = new StringBuilder();

    // 1. Send the command
    stream.WriteLine(command);

    // 2. Bidirectional Bridge
    // This task reads from the SSH stream and writes to your LOCAL console
    var readTask = Task.Run(async () => {
        var buffer = new byte[1024];
        while (client.IsConnected && !token.IsCancellationRequested)
        {
            if (stream.DataAvailable)
            {
                int read = await stream.ReadAsync(buffer, 0, buffer.Length, token);
                if (read > 0)
                {
                    var text = Encoding.UTF8.GetString(buffer, 0, read);
                    output.Append(text);
                    Console.Write(text); // Use Write, not WriteLine, to preserve terminal formatting
                }
            }
            await Task.Delay(50, token); // Small delay to prevent CPU spiking
        }
    }, token);

    // 3. This task reads from your LOCAL keyboard and sends it to the REMOTE server
    var writeTask = Task.Run(async () => {
        while (client.IsConnected && !token.IsCancellationRequested)
        {
            if (Console.KeyAvailable)
            {
                var key = Console.ReadKey(intercept: true);
                if (key.Key == ConsoleKey.Enter) stream.WriteLine("");
                else stream.Write(key.KeyChar.ToString());
            }
            await Task.Delay(10, token);
        }
    }, token);

    // In a real CLI, you'd wait for a specific exit condition or user escape
    // For certbot, you might wait until the stream's "Expect" pattern matches or the user hits Ctrl+C
    await Task.WhenAny(readTask, writeTask); 

    return new SshCommandResult(0, output.ToString(), "");
}
    
    
    
    */
}
