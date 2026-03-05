namespace Vexit.SSH.Constants;

/// <summary>
/// Standard failure codes for SSH operations
/// </summary>
public static class FailureCodes
{
    // SSH Host Resolution Errors
    public const string SSH_HOST_NOT_FOUND = "SSH_HOST_NOT_FOUND";
    public const string SSH_HOST_ALREADY_EXISTS = "SSH_HOST_ALREADY_EXISTS";
    public const string SSH_CONFIG_READ_ERROR = "SSH_CONFIG_READ_ERROR";
    public const string SSH_CONFIG_WRITE_ERROR = "SSH_CONFIG_WRITE_ERROR";
    public const string SSH_CONFIG_UPDATE_FAILED = "SSH_CONFIG_UPDATE_FAILED";
    public const string SSH_CONNECTION_FAILED = "SSH_CONNECTION_FAILED";
    public const string SSH_AUTHENTICATION_FAILED = "SSH_AUTHENTICATION_FAILED";
    public const string SSH_KEY_GENERATION_FAILED = "SSH_KEY_GENERATION_FAILED";
    public const string SSH_INVALID_HOST_ALIAS = "SSH_INVALID_HOST_ALIAS";
    public const string SSH_INVALID_PARAMETERS = "SSH_INVALID_PARAMETERS";

    // SSH Command Execution Errors
    public const string SSH_COMMAND_EXECUTION_FAILED = "SSH_COMMAND_EXECUTION_FAILED";

}