using GitlabLicenseGenerator.Core.Licensing.Models;
using Microsoft.Extensions.Configuration;
using License = GitlabLicenseGenerator.Core.Licensing.Models.License;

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

            var exitCode = LicenseGenerationOrchestrator.Generate(options, TextWriter.Null, TextWriter.Null);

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

            var exitCode = LicenseGenerationOrchestrator.Generate(options, TextWriter.Null, TextWriter.Null);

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

            var exitCode = LicenseGenerationOrchestrator.Generate(options, TextWriter.Null, TextWriter.Null);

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
            using var output = new StringWriter();

            var exitCode = LicenseGenerationOrchestrator.Generate(options, output, TextWriter.Null);

            Assert.Equal(LicenseGenerationExitCode.Success, exitCode);
            Assert.True(File.Exists(options.PublicKeyPath));
            Assert.True(File.Exists(options.PrivateKeyPath));
            Assert.True(File.Exists(options.OutputPath));
            Assert.True(File.Exists(options.PlainLicensePath));

            using var publicKey = RSA.Create();
            publicKey.ImportFromPem(File.ReadAllText(options.PublicKeyPath));
            var license = LicenseCodec.Import(File.ReadAllText(options.OutputPath), publicKey);
            var purchases = license.Restrictions!.AddOnProducts;
            Assert.Equal(8, purchases.Count);
            Assert.DoesNotContain("duo_amazon_q", purchases.Keys);
            Assert.Equal(1_000_000, Assert.Single(purchases["self_hosted_dap"]).Quantity);
            Assert.Equal("poc-self_hosted_dap", purchases["self_hosted_dap"][0].PurchaseXid);
            Assert.Contains("selection: duo_enterprise", output.ToString());
        }
        finally
        {
            Directory.Delete(tempRoot, true);
        }
    }

    [Fact]
    public void Generate_WithExplicitAmazonQPurchase_IncludesItInImportedLicense()
    {
        var tempRoot = Directory.CreateTempSubdirectory("glgen-cli-test-").FullName;
        try
        {
            var options = CreateOptions(tempRoot);
            options.AddOnPurchases["duo_amazon_q"] =
            [
                new LicenseAddOnPurchase
                {
                    Quantity = 25,
                    StartedOn = new DateOnly(2026, 1, 1),
                    ExpiresOn = new DateOnly(2027, 1, 1),
                    PurchaseXid = "explicit-amazon-q-purchase"
                }
            ];
            using var output = new StringWriter();

            var exitCode = LicenseGenerationOrchestrator.Generate(options, output, TextWriter.Null);

            Assert.Equal(LicenseGenerationExitCode.Success, exitCode);
            Assert.Contains("selection: duo_amazon_q", output.ToString());
            using var publicKey = RSA.Create();
            publicKey.ImportFromPem(File.ReadAllText(options.PublicKeyPath));
            var license = LicenseCodec.Import(File.ReadAllText(options.OutputPath), publicKey);
            var purchase = Assert.Single(license.Restrictions!.AddOnProducts["duo_amazon_q"]);
            Assert.Equal(25, purchase.Quantity);
            Assert.Equal("explicit-amazon-q-purchase", purchase.PurchaseXid);
        }
        finally
        {
            Directory.Delete(tempRoot, true);
        }
    }

    [Fact]
    public void Generate_WhenAddOnsAreDisabled_ReportsHowToEnableThem()
    {
        var tempRoot = Directory.CreateTempSubdirectory("glgen-cli-test-").FullName;
        try
        {
            var options = CreateOptions(tempRoot);
            options.IncludeAddOns = false;
            using var output = new StringWriter();

            var exitCode = LicenseGenerationOrchestrator.Generate(options, output, TextWriter.Null);

            Assert.Equal(LicenseGenerationExitCode.Success, exitCode);
            Assert.Contains("License__IncludeAddOns=true", output.ToString());
            var license = JsonSerializer.Deserialize<License>(File.ReadAllText(options.PlainLicensePath!),
                LicenseJsonOptions.Default)!;
            Assert.Empty(license.Restrictions!.AddOnProducts);
        }
        finally
        {
            Directory.Delete(tempRoot, true);
        }
    }

    [Theory]
    [InlineData("false", false)]
    [InlineData("true", true)]
    public void ConfigurationBinding_RespectsExplicitIncludeAddOns(string value, bool expected)
    {
        var values = new Dictionary<string, string?> { ["License:IncludeAddOns"] = value };
        var options = new ConfigurationBuilder().AddInMemoryCollection(values).Build()
            .GetSection("License").Get<LicenseGenerationOptions>();

        Assert.NotNull(options);
        Assert.Equal(expected, options.IncludeAddOns);
    }

    [Fact]
    public void ConfigurationBinding_BindsExcludedAddOnProduct()
    {
        var values = new Dictionary<string, string?> { ["License:ExcludedAddOnProducts:0"] = "duo_amazon_q" };
        var options = new ConfigurationBuilder().AddInMemoryCollection(values).Build()
            .GetSection("License").Get<LicenseGenerationOptions>();

        Assert.NotNull(options);
        Assert.Equal("duo_amazon_q", Assert.Single(options.ExcludedAddOnProducts));
    }

    [Fact]
    public void Generate_WithExcludedDuoProduct_SelectsEnterprise()
    {
        var tempRoot = Directory.CreateTempSubdirectory("glgen-cli-test-").FullName;
        try
        {
            var options = CreateOptions(tempRoot);
            options.ExcludedAddOnProducts.Add("duo_amazon_q");
            using var output = new StringWriter();

            var exitCode = LicenseGenerationOrchestrator.Generate(options, output, TextWriter.Null);

            Assert.Equal(LicenseGenerationExitCode.Success, exitCode);
            Assert.Contains("selection: duo_enterprise", output.ToString());
            var license = JsonSerializer.Deserialize<License>(File.ReadAllText(options.PlainLicensePath!),
                LicenseJsonOptions.Default)!;
            Assert.DoesNotContain("duo_amazon_q", license.Restrictions!.AddOnProducts.Keys);
            Assert.Contains("self_hosted_dap", license.Restrictions.AddOnProducts.Keys);
        }
        finally
        {
            Directory.Delete(tempRoot, true);
        }
    }

    [Fact]
    public void Generate_WithUnknownExcludedProduct_FailsBeforeCreatingFiles()
    {
        var tempRoot = Directory.CreateTempSubdirectory("glgen-cli-test-").FullName;
        try
        {
            var options = CreateOptions(tempRoot);
            options.ExcludedAddOnProducts.Add("unknown_product");

            var exitCode = LicenseGenerationOrchestrator.Generate(options, TextWriter.Null, TextWriter.Null);

            Assert.Equal(LicenseGenerationExitCode.InvalidConfiguration, exitCode);
            Assert.False(File.Exists(options.PrivateKeyPath));
        }
        finally
        {
            Directory.Delete(tempRoot, true);
        }
    }

    [Fact]
    public void Generate_WithInvalidAddOnPurchase_FailsBeforeCreatingFiles()
    {
        var tempRoot = Directory.CreateTempSubdirectory("glgen-cli-test-").FullName;
        try
        {
            var options = CreateOptions(tempRoot);
            options.AddOnPurchases["unknown_product"] =
            [
                new LicenseAddOnPurchase
                {
                    Quantity = 0,
                    StartedOn = new DateOnly(2027, 1, 1),
                    ExpiresOn = new DateOnly(2026, 1, 1)
                }
            ];
            using var error = new StringWriter();

            var exitCode = LicenseGenerationOrchestrator.Generate(options, TextWriter.Null, error);

            Assert.Equal(LicenseGenerationExitCode.InvalidConfiguration, exitCode);
            Assert.Contains("unsupported product", error.ToString());
            Assert.Contains("Quantity must be greater than zero", error.ToString());
            Assert.Contains("ExpiresOn after StartedOn", error.ToString());
            Assert.Contains("PurchaseXid must not be empty", error.ToString());
            Assert.False(File.Exists(options.PublicKeyPath));
            Assert.False(File.Exists(options.PrivateKeyPath));
            Assert.False(File.Exists(options.OutputPath));
            Assert.False(File.Exists(options.PlainLicensePath));
        }
        finally
        {
            Directory.Delete(tempRoot, true);
        }
    }

    [Fact]
    public void Generate_WithGitLabIssuedAddOnPurchase_IncludesItInLicense()
    {
        var tempRoot = Directory.CreateTempSubdirectory("glgen-cli-test-").FullName;
        try
        {
            var options = CreateOptions(tempRoot);
            options.AddOnPurchases["self_hosted_dap"] =
            [
                new LicenseAddOnPurchase
                {
                    Quantity = 10,
                    StartedOn = new DateOnly(2026, 1, 1),
                    ExpiresOn = new DateOnly(2027, 1, 1),
                    PurchaseXid = "gitlab-issued-dap-purchase",
                    Trial = false
                }
            ];

            var exitCode = LicenseGenerationOrchestrator.Generate(options, TextWriter.Null, TextWriter.Null);

            Assert.Equal(LicenseGenerationExitCode.Success, exitCode);
            var license = JsonSerializer.Deserialize<License>(File.ReadAllText(options.PlainLicensePath!),
                LicenseJsonOptions.Default)!;
            Assert.Equal("gitlab-issued-dap-purchase",
                license.Restrictions!.AddOnProducts["self_hosted_dap"][0].PurchaseXid);
        }
        finally
        {
            Directory.Delete(tempRoot, true);
        }
    }

    [Fact]
    public void ConfigurationBinding_BindsOfflineAddOnPurchase()
    {
        var values = new Dictionary<string, string?>
        {
            ["License:IncludeAddOns"] = "true",
            ["License:AddOnPurchases:self_hosted_dap:0:Quantity"] = "10",
            ["License:AddOnPurchases:self_hosted_dap:0:StartedOn"] = "2026-01-01",
            ["License:AddOnPurchases:self_hosted_dap:0:ExpiresOn"] = "2027-01-01",
            ["License:AddOnPurchases:self_hosted_dap:0:PurchaseXid"] = "gitlab-issued-dap-purchase",
            ["License:AddOnPurchases:self_hosted_dap:0:Trial"] = "false"
        };

        var options = new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build()
            .GetSection("License")
            .Get<LicenseGenerationOptions>();

        Assert.NotNull(options);
        Assert.True(options.IncludeAddOns);
        var purchase = Assert.Single(options.AddOnPurchases["self_hosted_dap"]);
        Assert.Equal(10, purchase.Quantity);
        Assert.Equal(new DateOnly(2026, 1, 1), purchase.StartedOn);
        Assert.Equal(new DateOnly(2027, 1, 1), purchase.ExpiresOn);
        Assert.Equal("gitlab-issued-dap-purchase", purchase.PurchaseXid);
        Assert.False(purchase.Trial);
    }

    [Theory]
    [InlineData("private")]
    [InlineData("license")]
    [InlineData("plaintext")]
    [InlineData("same-outputs")]
    public void Generate_WithCollidingOutputPaths_FailsWithoutWritingFiles(string collision)
    {
        var tempRoot = Directory.CreateTempSubdirectory("glgen-cli-test-").FullName;
        try
        {
            var options = CreateOptions(tempRoot);
            var copiedPublicKey = Path.Combine(Path.GetDirectoryName(options.OutputPath)!, "public.key");
            switch (collision)
            {
                case "private": options.PrivateKeyPath = copiedPublicKey; break;
                case "license": options.OutputPath = copiedPublicKey; break;
                case "plaintext": options.PlainLicensePath = copiedPublicKey; break;
                case "same-outputs": options.PlainLicensePath = options.OutputPath; break;
            }

            var exitCode = LicenseGenerationOrchestrator.Generate(options, TextWriter.Null, TextWriter.Null);

            Assert.Equal(LicenseGenerationExitCode.InvalidConfiguration, exitCode);
            Assert.False(File.Exists(options.PublicKeyPath));
            Assert.False(File.Exists(options.PrivateKeyPath));
            Assert.False(File.Exists(options.OutputPath));
            Assert.False(File.Exists(options.PlainLicensePath));
        }
        finally
        {
            Directory.Delete(tempRoot, true);
        }
    }

    [Fact]
    public void Generate_WithMismatchedKeyPair_FailsWithoutWritingOutput()
    {
        var tempRoot = Directory.CreateTempSubdirectory("glgen-cli-test-").FullName;
        try
        {
            var options = CreateOptions(tempRoot);
            using var privateKey = RSA.Create(2048);
            using var otherKey = RSA.Create(2048);
            File.WriteAllText(options.PrivateKeyPath, privateKey.ExportRSAPrivateKeyPem());
            File.WriteAllText(options.PublicKeyPath, otherKey.ExportSubjectPublicKeyInfoPem());

            var exitCode = LicenseGenerationOrchestrator.Generate(options, TextWriter.Null, TextWriter.Null);

            Assert.Equal(LicenseGenerationExitCode.KeyLoadFailed, exitCode);
            Assert.False(File.Exists(options.OutputPath));
            Assert.False(File.Exists(options.PlainLicensePath));
            Assert.False(File.Exists(Path.Combine(Path.GetDirectoryName(options.OutputPath)!, "public.key")));
        }
        finally
        {
            Directory.Delete(tempRoot, true);
        }
    }

    [Theory]
    [InlineData(255, true)]
    [InlineData(256, false)]
    public void Generate_ValidatesPurchaseXidLength(int length, bool valid)
    {
        var tempRoot = Directory.CreateTempSubdirectory("glgen-cli-test-").FullName;
        try
        {
            var options = CreateOptions(tempRoot);
            options.AddOnPurchases["self_hosted_dap"] =
            [
                new LicenseAddOnPurchase
                {
                    Quantity = 1,
                    StartedOn = new DateOnly(2026, 1, 1),
                    ExpiresOn = new DateOnly(2027, 1, 1),
                    PurchaseXid = new string('x', length)
                }
            ];

            var exitCode = LicenseGenerationOrchestrator.Generate(options, TextWriter.Null, TextWriter.Null);

            Assert.Equal(valid ? LicenseGenerationExitCode.Success : LicenseGenerationExitCode.InvalidConfiguration, exitCode);
            if (!valid)
                Assert.False(File.Exists(options.PrivateKeyPath));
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