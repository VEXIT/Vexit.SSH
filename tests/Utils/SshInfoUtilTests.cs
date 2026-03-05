using Xunit;
using FluentAssertions;
using Vexit.SSH.Utils;
using Vexit.SSH.Enums;
using Vexit.SSH.Constants;

namespace Vexit.SSH.Tests.Utils;

public class SshInfoUtilTests
{
    [Theory]
    [InlineData(null, null, "id_ed25519")]
    [InlineData(null, "ed25519", "id_ed25519")]
    [InlineData(null, "rsa", "id_rsa")]
    [InlineData("myhost", null, "id_ed25519_myhost")]
    [InlineData("myhost", "ed25519", "id_ed25519_myhost")]
    [InlineData("myhost", "rsa", "id_rsa_myhost")]
    [InlineData("test-server", "ed25519", "id_ed25519_test-server")]
    public void GetPrivateKeyFileName_ReturnsCorrectFormat(string? hostAlias, string? encryptionAlgo, string expected)
    {
        // Act
        var result = SshInfoUtil.GetPrivateKeyFileName(hostAlias, encryptionAlgo);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("myhost", null, "id_ed25519_myhost.pub")]
    [InlineData("myhost", "rsa", "id_rsa_myhost.pub")]
    [InlineData("server1", "ed25519", "id_ed25519_server1.pub")]
    public void GetPublicKeyFileName_ReturnsCorrectFormat(string hostAlias, string? encryptionAlgo, string expected)
    {
        // Act
        var result = SshInfoUtil.GetPublicKeyFileName(hostAlias, encryptionAlgo);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("myhost", null, "id_ed25519_myhost")]
    [InlineData("myhost", "rsa", "id_rsa_myhost")]
    public void GetPrivateKeyFilePath_ConstructsFullPath(string hostAlias, string? encryptionAlgo, string expectedFileName)
    {
        // Act
        var result = SshInfoUtil.GetPrivateKeyFilePath(hostAlias, encryptionAlgo);

        // Assert
        result.Should().EndWith(expectedFileName);
        result.Should().Contain(SshInfo.SshDirPath);
    }

    [Theory]
    [InlineData("myhost", null, "id_ed25519_myhost.pub")]
    [InlineData("myhost", "rsa", "id_rsa_myhost.pub")]
    public void GetPublicKeyFilePath_ConstructsFullPath(string hostAlias, string? encryptionAlgo, string expectedFileName)
    {
        // Act
        var result = SshInfoUtil.GetPublicKeyFilePath(hostAlias, encryptionAlgo);

        // Assert
        result.Should().EndWith(expectedFileName);
        result.Should().Contain(SshInfo.SshDirPath);
    }

    [Theory]
    [InlineData("myhost", null, "~/.ssh/id_ed25519_myhost")]
    [InlineData("myhost", "rsa", "~/.ssh/id_rsa_myhost")]
    [InlineData("server1", "ed25519", "~/.ssh/id_ed25519_server1")]
    public void GetIdentityFilePath_ReturnsUnixFormattedPath(string hostAlias, string? encryptionAlgo, string expected)
    {
        // Act
        var result = SshInfoUtil.GetIdentityFilePath(hostAlias, encryptionAlgo);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void GetDefaultIdentityFilePaths_ReturnsExpectedAlgorithms()
    {
        // Act
        var paths = SshInfoUtil.GetDefaultIdentityFilePaths();

        // Assert
        paths.Should().NotBeNull();
        paths.Should().HaveCount(EncryptionAlgoSE.List.Count);

        foreach (var algo in EncryptionAlgoSE.List)
        {
            var expectedFile = $"id_{algo.Name.ToLowerInvariant()}";
            paths.Should().Contain(path => path.Contains(expectedFile));
        }

        // All paths should be in the SSH directory
        paths.Should().AllSatisfy(path => path.Should().Contain(SshInfo.SshDirPath));
    }

    [Fact]
    public void GetDefaultIdentityFilePaths_ReturnsReadOnlyCollection()
    {
        // Act
        var paths = SshInfoUtil.GetDefaultIdentityFilePaths();

        // Assert
        paths.Should().BeAssignableTo<IReadOnlyList<string>>();
    }

    [Fact]
    public void GetPrivateKeyFileName_HandlesCaseInsensitiveAlgorithm()
    {
        // Act
        var result = SshInfoUtil.GetPrivateKeyFileName("myhost", "ED25519");

        // Assert
        result.Should().Be("id_ed25519_myhost");
    }

    [Fact]
    public void GetPublicKeyFileName_AllowsNullHostAlias()
    {
        // Act
        var result = SshInfoUtil.GetPublicKeyFileName(null!);

        // Assert
        result.Should().Be("id_ed25519.pub");
    }

    [Fact]
    public void GetPrivateKeyFilePath_AllowsNullHostAlias()
    {
        // Act
        var result = SshInfoUtil.GetPrivateKeyFilePath(null!);

        // Assert
        result.Should().Contain(SshInfo.SshDirPath);
        result.Should().EndWith("id_ed25519");
    }

    [Fact]
    public void GetPublicKeyFilePath_AllowsNullHostAlias()
    {
        // Act
        var result = SshInfoUtil.GetPublicKeyFilePath(null!, null);

        // Assert
        result.Should().Contain(SshInfo.SshDirPath);
        result.Should().EndWith("id_ed25519.pub");
    }
}
