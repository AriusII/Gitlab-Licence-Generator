namespace GitlabLicenseGenerator.Core.Licensing.Services;

public static class LicenseFactory
{
    private static readonly DateOnly StartsAt = new(1976, 4, 1);
    private const int PocPurchaseQuantity = 1_000_000;

    public static License Create(LicenseGenerationOptions options)
    {
        var plan = LicensePlanCatalog.Normalize(options.Plan);
        var expiresAt = new DateOnly(options.ExpireYear, 4, 1);

        var restrictions = new LicenseRestrictions
        {
            Plan = plan,
            ActiveUserCount = options.UserCount,
            Trial = false,
            ReconciliationCompleted = true
        };

        foreach (var feature in LicenseFeatureCatalog.FeaturesForPlan(plan))
            restrictions.FeatureUserCounts[feature] = options.UserCount;

        foreach (var (addOnName, count) in LicenseAddOnCatalog.LegacyAddOns)
            restrictions.AddOns[addOnName] = count;

        if (options.IncludeAddOns)
        {
            foreach (var product in LicenseAddOnCatalog.AllAddOnProducts)
            {
                if (product == "duo_amazon_q" && options.AddOnPurchases?.ContainsKey(product) != true)
                    continue;

                restrictions.AddOnProducts[product] =
                [
                    new LicenseAddOnPurchase
                    {
                        Quantity = PocPurchaseQuantity,
                        StartedOn = StartsAt,
                        ExpiresOn = expiresAt,
                        PurchaseXid = $"poc-{product}",
                        Trial = false
                    }
                ];
            }

            if (options.AddOnPurchases is not null)
                foreach (var (product, purchases) in options.AddOnPurchases)
                    restrictions.AddOnProducts[product] = [.. purchases];

            if (options.ExcludedAddOnProducts is not null)
                foreach (var product in options.ExcludedAddOnProducts)
                    restrictions.AddOnProducts.Remove(product);
        }

        return new License
        {
            Licensee = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["Name"] = options.Name,
                ["Company"] = options.Company,
                ["Email"] = options.Email
            },

            StartsAt = StartsAt,
            ExpiresAt = expiresAt,

            BlockChangesAt = expiresAt,
            CloudLicensingEnabled = true,
            OfflineCloudLicensingEnabled = true,

            Restrictions = restrictions
        };
    }
}