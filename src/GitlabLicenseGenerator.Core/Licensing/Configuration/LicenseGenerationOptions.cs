namespace GitlabLicenseGenerator.Core.Licensing.Configuration;

public sealed class LicenseGenerationOptions
{
    public string Name { get; set; } = "Tim Cook";

    public string Company { get; set; } = "Apple Computer, Inc.";

    public string Email { get; set; } = "tcook@apple.com";

    public string Plan { get; set; } = "ultimate";

    public int UserCount { get; set; } = int.MaxValue;

    public int ExpireYear { get; set; } = 2500;

    public bool IncludeAddOns { get; set; } = true;

    public Dictionary<string, List<LicenseAddOnPurchase>> AddOnPurchases { get; set; } =
        new(StringComparer.Ordinal);

    public List<string> ExcludedAddOnProducts { get; set; } = [];

    public string PublicKeyPath { get; set; } = "keys/public.key";

    public string PrivateKeyPath { get; set; } = "keys/private.key";

    public bool RegenerateKeys { get; set; }

    public string OutputPath { get; set; } = "output/result.gitlab-license";

    public string? PlainLicensePath { get; set; } = "output/license.json";
}