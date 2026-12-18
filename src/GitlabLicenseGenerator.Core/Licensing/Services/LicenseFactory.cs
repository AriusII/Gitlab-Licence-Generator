using GitlabLicenseGenerator.Core.Licensing.Catalogs;
using GitlabLicenseGenerator.Core.Licensing.Configuration;
using GitlabLicenseGenerator.Core.Licensing.Models;

namespace GitlabLicenseGenerator.Core.Licensing.Services;

public static class LicenseFactory
{
    private static readonly DateOnly StartsAt = new(1976, 4, 1);
    private static readonly DateOnly AddOnWindowStart = new(2020, 1, 1);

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

        if (!options.IncludeAddOns)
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
        foreach (var addOn in LicenseAddOnCatalog.AllAddOnProducts)
            restrictions.AddOnProducts[addOn] =
            [
                new LicenseAddOnPurchase
                {
                    Quantity = options.UserCount,
                    StartedOn = AddOnWindowStart,
                    ExpiresOn = expiresAt,
                    Trial = false
                }
            ];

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