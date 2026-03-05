using FluentAssertions;
using Vexit.SSH.Constants;
using Vexit.SSH.Models;
using Vexit.SSH.Services;
using Xunit;

namespace Vexit.SSH.Tests.Services;

public class SshServiceTests
{
    [Fact]
    public async Task ExecuteAsync_WhenNotConnected_ThrowsInvalidOperationException()
    {
        var service = new SshService();

        Func<Task> act = async () => await service.ExecuteAsync("echo hello");

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*not connected*");
    }

    [Fact]
    public async Task ExecuteStreamingAsync_WhenNotConnected_ThrowsInvalidOperationException()
    {
        var service = new SshService();

        Func<Task> act = async () => await service.ExecuteStreamingAsync("echo hello", _ => { }, _ => { });

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*not connected*");
    }

    [Fact]
    public async Task ExecuteStreamingAsync_WithConsoleModeFalse_WhenNotConnected_ThrowsInvalidOperationException()
    {
        var service = new SshService();

        Func<Task> act = async () => await service.ExecuteStreamingAsync("echo hello", streamToConsole: false);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*not connected*");
    }

    [Fact]
    public async Task Connect_WithHostMissingIp_ReturnsInvalidParametersFailure()
    {
        var service = new SshService();
        var host = new SshConfigHost
        {
            Alias = "test-host",
            IP = "",
            Username = "admin",
            IdentityFile = "/tmp/fake-id",
            Port = 22
        };

        var result = await service.Connect(host);

        result.IsFailure.Should().BeTrue();
        result.ErrorCode.Should().Be(FailureCodes.SSH_INVALID_PARAMETERS);
        result.Message.Should().Contain("IP address is required");
    }

    [Fact]
    public async Task Connect_WithHostMissingUsername_ReturnsInvalidParametersFailure()
    {
        var service = new SshService();
        var host = new SshConfigHost
        {
            Alias = "test-host",
            IP = "127.0.0.1",
            Username = "",
            IdentityFile = "/tmp/fake-id",
            Port = 22
        };

        var result = await service.Connect(host);

        result.IsFailure.Should().BeTrue();
        result.ErrorCode.Should().Be(FailureCodes.SSH_INVALID_PARAMETERS);
        result.Message.Should().Contain("Username is required");
    }

    [Fact]
    public async Task Connect_WithNonExistingIdentityFile_ReturnsKeyGenerationFailure()
    {
        var service = new SshService();
        var host = new SshConfigHost
        {
            Alias = "test-host",
            IP = "127.0.0.1",
            Username = "admin",
            IdentityFile = Path.Combine(Path.GetTempPath(), $"missing-key-{Guid.NewGuid():N}"),
            Port = 22
        };

        var result = await service.Connect(host);

        result.IsFailure.Should().BeTrue();
        result.ErrorCode.Should().Be(FailureCodes.SSH_KEY_GENERATION_FAILED);
        result.Message.Should().Contain("does not exist");
    }

    [Fact]
    public void Disconnect_WhenNotConnected_DoesNotThrow()
    {
        var service = new SshService();

        Action act = () => service.Disconnect();

        act.Should().NotThrow();
    }
}
