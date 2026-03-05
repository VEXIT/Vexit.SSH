/*************************************************************
 *
 *  Copyright    : © VEXIT 2025, www.vexit.com
 *  Author       : Vex Tatarevic
 *  Date Created : 2025-12-18 - SSH host configuration model with exact same properties as the host records in ~/.ssh/config file
 *  Date Updated :
 *
 *************************************************************/

namespace Vexit.SSH.Models;

/// <summary>
/// Represents raw/serializable Host entry with exact same properties as in ~/.ssh/config file
/// </summary>
public class SshConfigHostRaw
{
    /// <summary>
    /// Alias/name used to identify this host in SSH config
    /// </summary>
    public string Host { get; set; } = null!;

    /// <summary>
    /// IP address of the SSH server.
    /// </summary>
    public string HostName { get; set; } = null!;

    /// <summary>
    /// Port number on which server is listening for SSH connections (default: 22)
    /// </summary>
    public int Port { get; set; } = 22;

    /// <summary>
    /// Username of the account to which SSH will connect on this host (default: admin)
    /// </summary>
    public string User { get; set; } = null!;

    /// <summary>
    /// File-path to the SSH private key file used for connecting to this host
    /// </summary>
    public string IdentityFile { get; set; } = null!;
}
