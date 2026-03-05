/*************************************************************
 *
 *  Copyright    : © VEXIT 2025, www.vexit.com
 *  Author       : Vex Tatarevic
 *  Date Created : 2025-12-18 - SSH host configuration model
 *  Date Updated :
 *
 *************************************************************/

using Vexit.SSH.Enums;

namespace Vexit.SSH.Models;

/// <summary>
/// Represents normalized Host entry in ~/.ssh/config file
/// </summary>
public class SshConfigHost
{

    /// <summary>
    /// Maps to <c>Host</c> in ~/.ssh/config  <br />
    /// Alias/name used to identify this host in SSH config.
    /// </summary>
    public string Alias { get; set; } = null!;

    /// <summary>
    /// Maps to <c>HostName</c> in ~/.ssh/config  <br />
    /// IP address of the SSH server.
    /// </summary>
    public string IP { get; set; } = null!;


    /// <summary>
    /// Maps to <c>Port</c> in ~/.ssh/config  <br />
    /// Port number on which server is listening for SSH connections (default: 22)
    /// </summary>
    public int Port { get; set; } = 22;

    /// <summary>
    /// Maps to <c>User</c> in ~/.ssh/config  <br />
    /// Username of the account to which SSH will connect on this host (default: admin)
    /// </summary>
    public string Username { get; set; } = null!;


    /// <summary>
    /// Maps to <c>IdentityFile</c> in ~/.ssh/config  <br />
    /// File-path to the SSH private key file used for connecting to this host
    /// </summary>
    public string IdentityFile { get; set; } = null!;

    /// <summary>
    /// Not defined in host record in ~/.ssh/config  <br />  
    /// Encryption algorithm for SSH keys (e.g., "ed25519", "rsa").
    /// </summary>
    public EncryptionAlgoSE EncryptionAlgo { get; set; } = EncryptionAlgoSE.Ed25519;
}
