/*************************************************************
 *
 *  Copyright    : © VEXIT 2026, www.vexit.com
 *  Author       : Vex Tatarevic
 *  Date Created : 2026-02-27 - SSH interactive service interface
 *  Date Updated :
 *
 *************************************************************/

namespace Vexit.SSH.Services;

public interface ISshInteractiveService
{
    Task RunInteractiveAsync(string command, CancellationToken token = default);
}