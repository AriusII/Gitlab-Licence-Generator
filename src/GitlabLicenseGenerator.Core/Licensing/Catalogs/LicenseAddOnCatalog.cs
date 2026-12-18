namespace GitlabLicenseGenerator.Core.Licensing.Catalogs;

public static class LicenseAddOnCatalog
{
    public static readonly FrozenSet<string> AllAddOnProducts = new[]
        {
            "duo_pro",
            "duo_enterprise",
            "duo_amazon_q",
            "duo_core",
            "self_hosted_dap",
            "gitlab_credits",
            "secrets_manager",
            "flex_offline",
            "orbit_promo"
        }
        .ToFrozenSet(StringComparer.Ordinal);

    public static readonly FrozenDictionary<string, int> LegacyAddOns =
        new Dictionary<string, int>(StringComparer.Ordinal)
            {
                ["GitLab_Auditor_User"] = 1,
                ["GitLab_FileLocks"] = 1,
                ["GitLab_Geo"] = 1
            }
            .ToFrozenDictionary(StringComparer.Ordinal);
}