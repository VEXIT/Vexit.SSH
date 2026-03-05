using FluentAssertions;
using Vexit.SSH.Constants;
using Vexit.SSH.Models;
using Vexit.SSH.Services;
using Xunit;

namespace Vexit.SSH.Tests.Services;

[Collection("SshConfigHostServiceSequential")]
public class SshConfigHostServiceTests : IDisposable
{
    private readonly string _originalUserHomeDir;
    private readonly string _testHomeDir;

    public SshConfigHostServiceTests()
    {
        _originalUserHomeDir = SshInfo.UserHomeDir;
        _testHomeDir = Path.Combine(Path.GetTempPath(), "vexit-ssh-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_testHomeDir);
        SshInfo.UserHomeDir = _testHomeDir;
    }

    [Fact]
    public async Task GetHostAsync_WhenConfigFileMissing_ReturnsReadError()
    {
        var service = new SshConfigHostService();

        var result = await service.GetHostAsync("missing");

        result.IsFailure.Should().BeTrue();
        result.ErrorCode.Should().Be(FailureCodes.SSH_CONFIG_READ_ERROR);
    }

    [Fact]
    public async Task CreateHostAsync_ThenGetHostAsync_ReturnsCreatedHost()
    {
        var service = new SshConfigHostService();
        var host = CreateSampleHost("my-host", "10.0.0.10", "admin", "~/.ssh/id_ed25519_my-host");

        var createResult = await service.CreateHostAsync(host);
        var getResult = await service.GetHostAsync("my-host");

        createResult.IsSuccess.Should().BeTrue();
        getResult.IsSuccess.Should().BeTrue();
        getResult.Data!.Alias.Should().Be("my-host");
        getResult.Data.IP.Should().Be("10.0.0.10");
        getResult.Data.Port.Should().Be(22);
        getResult.Data.Username.Should().Be("admin");
        getResult.Data.IdentityFile.Should().Be("~/.ssh/id_ed25519_my-host");
    }

    [Fact]
    public async Task CreateHostAsync_WhenHostAlreadyExists_ReturnsAlreadyExistsError()
    {
        var service = new SshConfigHostService();
        var host = CreateSampleHost("dup-host", "10.0.0.11", "admin", "~/.ssh/id_ed25519_dup-host");

        await service.CreateHostAsync(host);
        var secondCreate = await service.CreateHostAsync(host);

        secondCreate.IsFailure.Should().BeTrue();
        secondCreate.ErrorCode.Should().Be(FailureCodes.SSH_HOST_ALREADY_EXISTS);
    }

    [Fact]
    public async Task ListHostsAsync_ReturnsAllConfiguredHostAliases()
    {
        var service = new SshConfigHostService();
        await service.CreateHostAsync(CreateSampleHost("host-a", "10.0.0.1", "admin", "~/.ssh/id_ed25519_host-a"));
        await service.CreateHostAsync(CreateSampleHost("host-b", "10.0.0.2", "admin", "~/.ssh/id_ed25519_host-b"));

        var result = await service.ListHostsAsync();

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().Contain("host-a");
        result.Data.Should().Contain("host-b");
    }

    [Fact]
    public async Task UpdateHostAsync_WhenHostDoesNotExist_ReturnsHostNotFound()
    {
        var service = new SshConfigHostService();

        var result = await service.UpdateHostAsync(
            CreateSampleHost("missing-host", "10.10.10.10", "admin", "~/.ssh/id_ed25519_missing"));

        result.IsFailure.Should().BeTrue();
        result.ErrorCode.Should().Be(FailureCodes.SSH_HOST_NOT_FOUND);
    }

    [Fact]
    public async Task UpdateHostAsync_WhenHostExists_UpdatesStoredValues()
    {
        var service = new SshConfigHostService();
        await service.CreateHostAsync(CreateSampleHost("host-upd", "10.0.0.5", "admin", "~/.ssh/id_ed25519_old"));

        var updateResult = await service.UpdateHostAsync(
            CreateSampleHost("host-upd", "10.0.0.55", "root", "~/.ssh/id_rsa_new", 2222));

        var getResult = await service.GetHostAsync("host-upd");

        updateResult.IsSuccess.Should().BeTrue();
        getResult.IsSuccess.Should().BeTrue();
        getResult.Data!.IP.Should().Be("10.0.0.55");
        getResult.Data.Port.Should().Be(2222);
        getResult.Data.Username.Should().Be("root");
        getResult.Data.IdentityFile.Should().Be("~/.ssh/id_rsa_new");
    }

    [Fact]
    public async Task DeleteHostAsync_WhenHostExists_RemovesHostFromConfig()
    {
        var service = new SshConfigHostService();
        await service.CreateHostAsync(CreateSampleHost("host-del", "10.0.0.9", "admin", "~/.ssh/id_ed25519_host-del"));

        var deleteResult = await service.DeleteHostAsync("host-del");
        var getResult = await service.GetHostAsync("host-del");

        deleteResult.IsSuccess.Should().BeTrue();
        deleteResult.Data.Should().BeTrue();
        getResult.IsFailure.Should().BeTrue();
        getResult.ErrorCode.Should().Be(FailureCodes.SSH_HOST_NOT_FOUND);
    }

    [Fact]
    public async Task DeleteHostAsync_WhenHostMissing_ReturnsHostNotFound()
    {
        var service = new SshConfigHostService();

        var result = await service.DeleteHostAsync("missing-del");

        result.IsFailure.Should().BeTrue();
        result.ErrorCode.Should().Be(FailureCodes.SSH_HOST_NOT_FOUND);
    }

    public void Dispose()
    {
        SshInfo.UserHomeDir = _originalUserHomeDir;
        if (Directory.Exists(_testHomeDir))
        {
            Directory.Delete(_testHomeDir, recursive: true);
        }
    }

    private static SshConfigHost CreateSampleHost(string alias, string ip, string user, string identity, int port = 22)
    {
        return new SshConfigHost
        {
            Alias = alias,
            IP = ip,
            Port = port,
            Username = user,
            IdentityFile = identity
        };
    }
}
