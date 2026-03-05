/*************************************************************
 *
 *  Copyright    : © VEXIT 2025, www.vexit.com
 *  Author       : Vex Tatarevic
 *  Date Created : 2025-12-18 - Host service implementation
 *  Date Updated :
 *
 *************************************************************/


using Vexit.Common.Models;
using Vexit.SSH.Models;

namespace Vexit.SSH.Services;

public interface ISshConfigHostService
{
    Task<Result<SshConfigHost>> GetHostAsync(string hostAlias);
    Task<Result<List<string>>> ListHostsAsync();
    Task<Result<SshConfigHost>> CreateHostAsync(SshConfigHost host);
    Task<Result<SshConfigHost>> UpdateHostAsync(SshConfigHost host);
    Task<Result<bool>> DeleteHostAsync(string hostAlias);
}