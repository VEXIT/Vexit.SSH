/*************************************************************
 *
 *  Copyright    : © VEXIT 2025, www.vexit.com
 *  Author       : Vex Tatarevic
 *  Date Created : 2025-12-18 - SSH information utility methods
 *  Date Updated :
 *
 *************************************************************/


using Vexit.SSH.Constants;
using Vexit.SSH.Enums;

namespace Vexit.SSH.Utils;

public static class SshInfoUtil
{

    public static string GetPrivateKeyFileName(string? hostAlias = null, string? encryptionAlgo = null)
    {
        encryptionAlgo = (encryptionAlgo ?? SshInfo.DefaultEncryptionAlgo.Name).ToLowerInvariant();
        return $"id_{encryptionAlgo}{(hostAlias != null ? $"_{hostAlias}" : "")}";
    }

    public static string GetPublicKeyFileName(string hostAlias, string? encryptionAlgo = null)
    {
        var privateKeyFileName = GetPrivateKeyFileName(hostAlias, encryptionAlgo);
        return $"{privateKeyFileName}.pub";
    }
    public static string GetPrivateKeyFilePath(string hostAlias, string? encryptionAlgo = null)
    {
        var privateKeyFileName = GetPrivateKeyFileName(hostAlias, encryptionAlgo);
        return Path.Combine(SshInfo.SshDirPath, privateKeyFileName);
    }

    public static string GetPublicKeyFilePath(string hostAlias, string? encryptionAlgo = null)
    {
        var publicKeyFileName = GetPublicKeyFileName(hostAlias, encryptionAlgo);
        return Path.Combine(SshInfo.SshDirPath, publicKeyFileName);
    }

    /// <summary>
    /// This is the value assigned to the IdentityFile property in the SSH config file. <br/>
    /// <strong>NOTE: It uses unix-formatted path.</strong> <br/>
    /// Example: ~/.ssh/id_ed25519_myhost
    /// </summary>
    /// <param name="hostAlias">The alias of the host</param>
    /// <param name="encryptionAlgo">The encryption algorithm to use</param>
    /// <returns>The path to the identity file</returns>
    public static string GetIdentityFilePath(string hostAlias, string? encryptionAlgo = null)
    {
        var privateKeyFileName = GetPrivateKeyFileName(hostAlias, encryptionAlgo);
        var sshDirName = SshInfo.SshDirName;
        return $"~/{sshDirName}/{privateKeyFileName}";
    }

    /// <summary>
    /// Gets the default SSH identity file paths in order of preference. <br/>
    /// Mimics SSH client's default behavior: id_ed25519, id_rsa.
    /// </summary>
    /// <returns>List of default identity file paths.</returns>
    public static IReadOnlyList<string> GetDefaultIdentityFilePaths()
    {
        var paths = new List<string>();
        foreach (var algo in EncryptionAlgoSE.List)
        {
            var fileName = GetPrivateKeyFileName(null, algo.Name);
            var filePath = Path.Combine(SshInfo.SshDirPath, fileName);
            paths.Add(filePath);
        }
        return paths.AsReadOnly();
    }
}