/*************************************************************
 *
 *  Copyright    : © VEXIT 2025, www.vexit.com
 *  Author       : Vex Tatarevic
 *  Date Created : 2025-12-17 - SSH command result model
 *  Date Updated :
 *
 *************************************************************/

namespace Vexit.SSH.Models;

public record SshCommandResult(
    int ExitCode,
    string Output,
    string Error
);
