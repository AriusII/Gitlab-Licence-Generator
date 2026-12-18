using GitlabLicenseGenerator.Core.Licensing.Models;

namespace GitlabLicenseGenerator.Core.Licensing.Services;

public static class LicenseAddOnEntitlementService
{
    public const string DuoEnterprise = "duo_enterprise";
    public const string DuoPro = "duo_pro";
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
        var entitlements = new Dictionary<string, LicenseAddOnEntitlement>(StringComparer.Ordinal);

        if (restrictions is null)
            return entitlements;

        foreach (var (name, purchases) in restrictions.AddOnProducts)
        {
            var activePurchases = purchases
                .Where(p => IsActivePurchase(p, effectiveDate) && p.Quantity > 0)
                .ToList();

            if (activePurchases.Count == 0)
                continue;

            entitlements[name] = new LicenseAddOnEntitlement
            {
                Name = name,
                Quantity = activePurchases.Sum(p => p.Quantity),
                StartedOn = activePurchases.Where(p => p.StartedOn is not null).Select(p => p.StartedOn!.Value).Min(),
                ExpiresOn = activePurchases.Where(p => p.ExpiresOn is not null).Select(p => p.ExpiresOn!.Value).Max(),
                PurchaseXid = activePurchases.Select(p => p.PurchaseXid).FirstOrDefault(v => !string.IsNullOrWhiteSpace(v)),
                Trial = activePurchases.All(p => p.Trial)
            };
        }

        return entitlements;
    }

    public static string? ResolvePreferredDuoProduct(
        IReadOnlyDictionary<string, LicenseAddOnEntitlement> entitlements)
    {
        if (entitlements.TryGetValue(DuoEnterprise, out var enterprise) && enterprise.Quantity > 0)
            return DuoEnterprise;

        if (entitlements.TryGetValue(DuoPro, out var duoPro) && duoPro.Quantity > 0)
            return DuoPro;

        if (entitlements.TryGetValue(DuoProLegacyAlias, out var duoProAlias) && duoProAlias.Quantity > 0)
            return DuoProLegacyAlias;

        return null;
    }

    private static bool IsActivePurchase(LicenseAddOnPurchase purchase, DateOnly asOf)
    {
        if (purchase.StartedOn is null || purchase.ExpiresOn is null)
            return false;

        return purchase.StartedOn.Value <= asOf && asOf < purchase.ExpiresOn.Value;
    }
}
