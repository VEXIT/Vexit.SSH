/*************************************************************
 *
 *  Copyright    : © VEXIT 2025, www.vexit.com
 *  Author       : Vex Tatarevic
 *  Date Created : 2025-12-18 - SSH information constants
 *  Date Updated :
 *
 **************************************************************/

using Vexit.SSH.Enums;

namespace Vexit.SSH.Constants;

public static class SshInfo
{
    //----------------------------------------
    //  Fields
    //----------------------------------------

    public const string RootUsername = "root";
    public const string AdminUsername = "admin";
    public const int DefaultPort = 22;
    public const string SshDirName = ".ssh";

    /// <summary>
    /// The file name for the config file - contains the SSH host configurations. </br>
    /// Each row in the file contains : <br/>
    /// Host [HOST_ALIAS]
    ///     HostName [HOST_IP] (or [HOST_DOMAIN_NAME])
    ///     Port [HOST_PORT]
    ///     User [USERNAME]
    ///     IdentityFile [PATH_TO_IDENTITY_FILE]
    /// </summary>
    public const string ConfigFileName = "config";

    /// <summary>
    /// The file name for the known hosts file - hosts this machine has previously connected to. </br>
    /// Each row in the file contains : <br/>
    /// [HOST_NAME]:[PORT] [ENCRYPTION_ALGO] [PUBLIC_KEY]
    ///  
    /// </summary>
    public const string KnownHostsFileName = "known_hosts";


    public static string UserHomeDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    public static EncryptionAlgoSE DefaultEncryptionAlgo = EncryptionAlgoSE.Ed25519;

    //----------------------------------------
    //  Properties
    //----------------------------------------
    public static string SshDirPath => Path.Combine(UserHomeDir, SshDirName);
    public static string ConfigFilePath => Path.Combine(SshDirPath, ConfigFileName);
    public static string KnownHostsFilePath => Path.Combine(SshDirPath, KnownHostsFileName);
}