namespace GitlabLicenseGenerator.Core.Licensing.Catalogs;

public static class LicensePlanCatalog
{
    public const string Starter = "starter";
    public const string Premium = "premium";
    public const string Ultimate = "ultimate";

    public static readonly FrozenSet<string> AllPlans =
        new[] { Starter, Premium, Ultimate }.ToFrozenSet(StringComparer.Ordinal);

    public static string Normalize(string? plan)
    {
        if (string.IsNullOrWhiteSpace(plan))
            return Ultimate;

        var normalized = plan.Trim().ToLowerInvariant();
        return AllPlans.Contains(normalized) ? normalized : Ultimate;
    }
}