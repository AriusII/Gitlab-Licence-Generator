namespace GitlabLicenseGenerator.Core.Licensing.Services;

public static class LicenseAddOnEntitlementService
{
    public const string DuoEnterprise = "duo_enterprise";
    public const string DuoPro = "duo_pro";
    public const string DuoAmazonQ = "duo_amazon_q";
    public const string DuoProLegacyAlias = "code_suggestions";

    public static IReadOnlyDictionary<string, LicenseAddOnEntitlement> BuildActiveEntitlements(
        License license,
        DateOnly? asOf = null)
    {
        return BuildActiveEntitlements(license.Restrictions, asOf);
    }

    public static IReadOnlyDictionary<string, LicenseAddOnEntitlement> BuildActiveEntitlements(
        LicenseRestrictions? restrictions,
        DateOnly? asOf = null)
    {
        var effectiveDate = asOf ?? DateOnly.FromDateTime(DateTime.UtcNow.Date);
        Dictionary<string, LicenseAddOnEntitlement> entitlements = [with(StringComparer.Ordinal)];

        if (restrictions is null)
            return entitlements;

        foreach (var (name, purchases) in restrictions.AddOnProducts)
        {
            if (!LicenseAddOnCatalog.AllAddOnProducts.Contains(name))
                continue;

            var activePurchases = purchases
                .Where(p => IsActivePurchase(p, effectiveDate))
                .ToList();

            if (activePurchases.Count == 0)
                continue;

            entitlements[name] = new LicenseAddOnEntitlement
            {
                Name = name,
                Quantity = activePurchases.Sum(p => p.Quantity),
                StartedOn = activePurchases.Min(p => p.StartedOn),
                ExpiresOn = activePurchases.Max(p => p.ExpiresOn),
                PurchaseXid = activePurchases.Select(p => p.PurchaseXid)
                    .FirstOrDefault(v => v is not null),
                Trial = activePurchases.All(p => p.Trial)
            };
        }

        return entitlements;
    }

    public static string? ResolvePreferredDuoProduct(
        IReadOnlyDictionary<string, LicenseAddOnEntitlement> entitlements)
    {
        if (entitlements.TryGetValue(DuoAmazonQ, out var amazonQ) && amazonQ.Quantity > 0)
            return DuoAmazonQ;

        if (entitlements.TryGetValue(DuoEnterprise, out var enterprise) && enterprise.Quantity > 0)
            return DuoEnterprise;

        if (entitlements.TryGetValue(DuoPro, out var duoPro) && duoPro.Quantity > 0)
            return DuoPro;

        return null;
    }

    private static bool IsActivePurchase(LicenseAddOnPurchase purchase, DateOnly asOf)
    {
        if (purchase.StartedOn is null || purchase.ExpiresOn is null)
            return false;

        return purchase.StartedOn.Value <= asOf && asOf < purchase.ExpiresOn.Value;
    }
}