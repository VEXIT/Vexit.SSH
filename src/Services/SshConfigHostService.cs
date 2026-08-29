/*************************************************************
 *
 *  Copyright    : © VEXIT 2025, www.vexit.com
 *  Author       : Vex Tatarevic
 *  Date Created : 2025-12-18 - Host service implementation
 *  Date Updated :
 *
 *************************************************************/


using Vexit.Common.BaseClasses;
using Vexit.Common.Models;
using Vexit.SSH.Constants;
using Vexit.SSH.Models;
using Vexit.SSH.Utils;

namespace Vexit.SSH.Services;

public class SshConfigHostService : ServiceBase, ISshConfigHostService
{
    public async Task<Result<SshConfigHost>> GetHostAsync(string hostAlias)
    {
        return await Task.Run(() => ReadFromSshConfig(hostAlias));
    }

    public async Task<Result<List<string>>> ListHostsAsync()
    {
        return await Task.Run(() => ListHostsFromSshConfig());
    }

    public async Task<Result<SshConfigHost>> CreateHostAsync(SshConfigHost host)
    {
        // First check if host already exists
        var existingHost = await GetHostAsync(host.Alias);
        if (existingHost.IsSuccess)
        {
            return Result<SshConfigHost>.Failure(
                failureCode: FC.SSH_HOST_ALREADY_EXISTS,
                failureMessage: $"Host '{host.Alias}' already exists");
        }

        // Add to config
        var updateResult = await Task.Run(() => UpdateSshConfig(host));
        if (updateResult.IsFailure)
        {
            return Failure<SshConfigHost>(updateResult);
        }

        return Result<SshConfigHost>.Success(host);
    }

    public async Task<Result<SshConfigHost>> UpdateHostAsync(SshConfigHost host)
    {
        // Check if host exists first
        var existingHost = await GetHostAsync(host.Alias);
        if (existingHost.IsFailure)
        {
            return Result<SshConfigHost>.Failure(
                failureCode: FC.SSH_HOST_NOT_FOUND,
                failureMessage: $"Host '{host.Alias}' does not exist");
        }

        // Update in config
        var updateResult = await Task.Run(() => UpdateSshConfig(host));
        if (updateResult.IsFailure)
        {
            return Failure<SshConfigHost>(updateResult);
        }

        return Result<SshConfigHost>.Success(host);
    }

    public async Task<Result<bool>> DeleteHostAsync(string hostAlias)
    {
        // Check if host exists first
        var existingHost = await GetHostAsync(hostAlias);
        if (existingHost.IsFailure)
        {
            return Result<bool>.Failure(
                failureCode: FC.SSH_HOST_NOT_FOUND,
                failureMessage: $"Host '{hostAlias}' does not exist");
        }

        // Remove from config
        var deleteResult = await Task.Run(() => RemoveHostFromConfigFile(hostAlias));
        if (deleteResult.IsFailure)
        {
            return Failure<bool>(deleteResult);
        }

        return Result<bool>.Success(true);
    }

    private Result<SshConfigHost> ReadFromSshConfig(string hostAlias)
    {
        try
        {
            var sshConfigPath = SshInfo.ConfigFilePath;

            if (!File.Exists(sshConfigPath))
            {
                return Result<SshConfigHost>.Failure(
                    failureCode: FC.SSH_CONFIG_READ_ERROR,
                    failureMessage: $"SSH config file not found at {sshConfigPath}");
            }

            var configContent = File.ReadAllText(sshConfigPath);
            var hostConfig = ParseSshHostConfig(configContent, hostAlias);

            if (hostConfig == null)
            {
                return Result<SshConfigHost>.Failure(
                    failureCode: FC.SSH_HOST_NOT_FOUND,
                    failureMessage: $"Host '{hostAlias}' not found in SSH config");
            }

            return Result<SshConfigHost>.Success(hostConfig);
        }
        catch (Exception ex)
        {
            return Result<SshConfigHost>.Failure(
                failureCode: FC.SSH_CONFIG_READ_ERROR,
                failureMessage: $"Failed to read SSH config: {ex.Message}");
        }
    }

    private Result<List<string>> ListHostsFromSshConfig()
    {
        try
        {
            var sshConfigPath = SshInfo.ConfigFilePath;

            if (!File.Exists(sshConfigPath))
            {
                return Result<List<string>>.Failure(
                    failureCode: FC.SSH_CONFIG_READ_ERROR,
                    failureMessage: $"SSH config file not found at {sshConfigPath}");
            }

            var configContent = File.ReadAllText(sshConfigPath);
            var hostAliases = ParseAllHostAliases(configContent);

            return Result<List<string>>.Success(hostAliases);
        }
        catch (Exception ex)
        {
            return Result<List<string>>.Failure(
                failureCode: FC.SSH_CONFIG_READ_ERROR,
                failureMessage: $"Failed to read SSH config: {ex.Message}");
        }
    }

    private Result UpdateSshConfig(SshConfigHost host)
    {
        try
        {
            var sshConfigPath = SshInfo.ConfigFilePath;

            var sshDir = Path.GetDirectoryName(sshConfigPath)!;
            if (!Directory.Exists(sshDir))
            {
                Directory.CreateDirectory(sshDir);
            }

            var configContent = File.Exists(sshConfigPath) ? File.ReadAllText(sshConfigPath) : "";

            // Remove existing host entry if it exists (for updates)
            configContent = RemoveHostFromConfigContent(configContent, host.Alias);

            // Add new host entry with proper visual separation
            var hostEntry = $"\n\nHost {host.Alias}\n  HostName {host.IP}\n  Port {host.Port}\n  User {host.Username}\n  IdentityFile {host.IdentityFile}\n";
            configContent += hostEntry;

            File.WriteAllText(sshConfigPath, configContent);
            return Result.Success();
        }
        catch (Exception ex)
        {
            return Result.Failure(
                failureCode: FC.SSH_CONFIG_WRITE_ERROR,
                failureMessage: $"Failed to update SSH config: {ex.Message}");
        }
    }

    private Result RemoveHostFromConfigFile(string hostAlias)
    {
        try
        {
            var sshConfigPath = SshInfo.ConfigFilePath;

            if (!File.Exists(sshConfigPath))
            {
                return Result.Failure(
                    failureCode: FC.SSH_CONFIG_READ_ERROR,
                    failureMessage: $"SSH config file not found at {sshConfigPath}");
            }

            var configContent = File.ReadAllText(sshConfigPath);
            configContent = RemoveHostFromConfigContent(configContent, hostAlias);

            File.WriteAllText(sshConfigPath, configContent);
            return Result.Success();
        }
        catch (Exception ex)
        {
            return Result.Failure(
                failureCode: FC.SSH_CONFIG_WRITE_ERROR,
                failureMessage: $"Failed to remove host from SSH config: {ex.Message}");
        }
    }

    private string RemoveHostFromConfigContent(string configContent, string hostAlias)
    {
        var lines = configContent.Split('\n');
        var result = new List<string>();
        bool inTargetHost = false;

        // First pass: remove the target host block
        foreach (var line in lines)
        {
            var trimmed = line.Trim();

            if (trimmed.StartsWith("Host ", StringComparison.OrdinalIgnoreCase))
            {
                var hostNames = trimmed.Substring(5).Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                inTargetHost = hostNames.Contains(hostAlias, StringComparer.OrdinalIgnoreCase);

                if (!inTargetHost)
                {
                    result.Add(line);
                }
            }
            else if (!inTargetHost)
            {
                result.Add(line);
            }
        }

        // Second pass: normalize blank lines throughout the file
        // Ensure at most one blank line before each Host entry
        var normalized = new List<string>();
        int consecutiveBlanks = 0;

        for (int i = 0; i < result.Count; i++)
        {
            var line = result[i];
            var trimmed = line.Trim();
            bool isBlank = string.IsNullOrWhiteSpace(line);

            // Check if next line is a Host directive
            bool nextIsHost = (i + 1 < result.Count) &&
                result[i + 1].Trim().StartsWith("Host ", StringComparison.OrdinalIgnoreCase);

            if (isBlank)
            {
                consecutiveBlanks++;

                // Only keep one blank line before Host entries
                if (nextIsHost && consecutiveBlanks <= 1)
                {
                    normalized.Add(line);
                }
                // Skip excessive blank lines
            }
            else
            {
                // Reset blank counter when we hit non-blank content
                consecutiveBlanks = 0;
                normalized.Add(line);
            }
        }

        // Clean up trailing blank lines at the end
        while (normalized.Count > 0 && string.IsNullOrWhiteSpace(normalized[^1]))
        {
            normalized.RemoveAt(normalized.Count - 1);
        }

        return string.Join('\n', normalized);
    }

    private static SshConfigHost? ParseSshHostConfig(string configContent, string hostAlias)
    {
        var lines = configContent.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        SshConfigHost? currentHost = null;
        bool inTargetHost = false;

        foreach (var line in lines)
        {
            var trimmedLine = line.Trim();

            // Skip comments and empty lines
            if (string.IsNullOrWhiteSpace(trimmedLine) || trimmedLine.StartsWith('#'))
                continue;

            // Check for Host directive
            if (trimmedLine.StartsWith("Host ", StringComparison.OrdinalIgnoreCase))
            {
                var hostNamesValue = StripInlineComment(trimmedLine.Substring(5).Trim());
                var hostNames = hostNamesValue.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                bool isTargetHost = hostNames.Contains(hostAlias, StringComparer.OrdinalIgnoreCase);

                if (isTargetHost)
                {
                    // Found our target host - start parsing it
                    currentHost = new SshConfigHost { Alias = hostAlias };
                    inTargetHost = true;
                }
                else if (inTargetHost)
                {
                    // We were parsing the target host but found a different host - stop parsing
                    inTargetHost = false;
                    // Don't reset currentHost yet, we'll return it at the end
                }
                // If we're not in target host and found a non-target host, do nothing
                continue;
            }

            // Parse host configuration if we're in the target host block
            if (inTargetHost && currentHost != null)
            {
                if (trimmedLine.StartsWith("HostName ", StringComparison.OrdinalIgnoreCase))
                {
                    currentHost.IP = StripInlineComment(trimmedLine.Substring(9).Trim());
                }
                else if (trimmedLine.StartsWith("Port ", StringComparison.OrdinalIgnoreCase))
                {
                    var portValue = StripInlineComment(trimmedLine.Substring(5).Trim());
                    if (int.TryParse(portValue, out var port))
                    {
                        currentHost.Port = port;
                    }
                }
                else if (trimmedLine.StartsWith("User ", StringComparison.OrdinalIgnoreCase))
                {
                    currentHost.Username = StripInlineComment(trimmedLine.Substring(5).Trim());
                }
                else if (trimmedLine.StartsWith("IdentityFile ", StringComparison.OrdinalIgnoreCase))
                {
                    currentHost.IdentityFile = StripInlineComment(trimmedLine.Substring(13).Trim());
                }
            }
        }

        return currentHost;
    }

    private static List<string> ParseAllHostAliases(string configContent)
    {
        var lines = configContent.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var hostAliases = new List<string>();

        foreach (var line in lines)
        {
            var trimmedLine = line.Trim();

            // Skip comments and empty lines
            if (string.IsNullOrWhiteSpace(trimmedLine) || trimmedLine.StartsWith('#'))
                continue;

            // Check for Host directive
            if (trimmedLine.StartsWith("Host ", StringComparison.OrdinalIgnoreCase))
            {
                var hostNamesValue = StripInlineComment(trimmedLine.Substring(5).Trim());
                var hostNames = hostNamesValue.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                hostAliases.AddRange(hostNames);
            }
        }

        return hostAliases;
    }

    private static string StripInlineComment(string value)
    {
        var commentIndex = value.IndexOf('#');
        return (commentIndex >= 0 ? value[..commentIndex] : value).Trim();
    }



}
