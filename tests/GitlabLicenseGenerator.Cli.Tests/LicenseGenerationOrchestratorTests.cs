using GitlabLicenseGenerator.Cli;
using GitlabLicenseGenerator.Core.Licensing.Configuration;

namespace GitlabLicenseGenerator.Cli.Tests;

public sealed class LicenseGenerationOrchestratorTests
{
    [Fact]
    public void Generate_WhenOnlyPublicKeyExists_FailsWithoutOverwritingExistingKey()
    {
        var tempRoot = Directory.CreateTempSubdirectory("glgen-cli-test-").FullName;
        try
        {
            var options = CreateOptions(tempRoot);
            File.WriteAllText(options.PublicKeyPath, "existing-public");
            var originalPublicContents = File.ReadAllText(options.PublicKeyPath);

            var exitCode = new LicenseGenerationOrchestrator()
                .Generate(options, TextWriter.Null, TextWriter.Null);

            Assert.Equal(LicenseGenerationExitCode.IncompleteKeyPair, exitCode);
            Assert.Equal(originalPublicContents, File.ReadAllText(options.PublicKeyPath));
            Assert.False(File.Exists(options.PrivateKeyPath));
        }
        finally
        {
            Directory.Delete(tempRoot, true);
        }
    }

    [Fact]
    public void Generate_WhenOnlyPrivateKeyExists_FailsWithoutOverwritingExistingKey()
    {
        var tempRoot = Directory.CreateTempSubdirectory("glgen-cli-test-").FullName;
        try
        {
            var options = CreateOptions(tempRoot);
            File.WriteAllText(options.PrivateKeyPath, "existing-private");
            var originalPrivateContents = File.ReadAllText(options.PrivateKeyPath);

            var exitCode = new LicenseGenerationOrchestrator()
                .Generate(options, TextWriter.Null, TextWriter.Null);

            Assert.Equal(LicenseGenerationExitCode.IncompleteKeyPair, exitCode);
            Assert.Equal(originalPrivateContents, File.ReadAllText(options.PrivateKeyPath));
            Assert.False(File.Exists(options.PublicKeyPath));
        }
        finally
        {
            Directory.Delete(tempRoot, true);
        }
    }

    [Fact]
    public void Generate_WithRegenerateKeysAndExistingPair_FailsWithoutDeletingKeys()
    {
        var tempRoot = Directory.CreateTempSubdirectory("glgen-cli-test-").FullName;
        try
        {
            var options = CreateOptions(tempRoot);
            using var rsa = RSA.Create(2048);
            File.WriteAllText(options.PrivateKeyPath, rsa.ExportRSAPrivateKeyPem());
            File.WriteAllText(options.PublicKeyPath, rsa.ExportSubjectPublicKeyInfoPem());
            var initialPrivate = File.ReadAllText(options.PrivateKeyPath);
            var initialPublic = File.ReadAllText(options.PublicKeyPath);
            options.RegenerateKeys = true;

            var exitCode = new LicenseGenerationOrchestrator()
                .Generate(options, TextWriter.Null, TextWriter.Null);

            Assert.Equal(LicenseGenerationExitCode.IncompleteKeyPair, exitCode);
            Assert.Equal(initialPrivate, File.ReadAllText(options.PrivateKeyPath));
            Assert.Equal(initialPublic, File.ReadAllText(options.PublicKeyPath));
        }
        finally
        {
            Directory.Delete(tempRoot, true);
        }
    }

    [Fact]
    public void Generate_WhenNoKeysExist_CreatesKeyPairAndLicense()
    {
        var tempRoot = Directory.CreateTempSubdirectory("glgen-cli-test-").FullName;
        try
        {
            var options = CreateOptions(tempRoot);

            var exitCode = new LicenseGenerationOrchestrator()
                .Generate(options, TextWriter.Null, TextWriter.Null);

            Assert.Equal(LicenseGenerationExitCode.Success, exitCode);
            Assert.True(File.Exists(options.PublicKeyPath));
            Assert.True(File.Exists(options.PrivateKeyPath));
            Assert.True(File.Exists(options.OutputPath));
            Assert.True(File.Exists(options.PlainLicensePath));
        }
        finally
        {
            Directory.Delete(tempRoot, true);
        }
    }

    private static LicenseGenerationOptions CreateOptions(string tempRoot)
    {
        var keysDirectory = Path.Combine(tempRoot, "keys");
        var outputDirectory = Path.Combine(tempRoot, "output");
        Directory.CreateDirectory(keysDirectory);
        Directory.CreateDirectory(outputDirectory);

        return new LicenseGenerationOptions
        {
            Name = "CLI Test",
            Company = "CLI Test Company",
            Email = "test@example.com",
            Plan = "ultimate",
            UserCount = 100,
            ExpireYear = 2500,
            IncludeAddOns = true,
            PublicKeyPath = Path.Combine(keysDirectory, "public.key"),
            PrivateKeyPath = Path.Combine(keysDirectory, "private.key"),
            OutputPath = Path.Combine(outputDirectory, "result.gitlab-license"),
            PlainLicensePath = Path.Combine(outputDirectory, "license.json")
        };
    }
}
