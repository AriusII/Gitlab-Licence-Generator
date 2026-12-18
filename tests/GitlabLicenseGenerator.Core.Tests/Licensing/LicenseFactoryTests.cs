using License = GitlabLicenseGenerator.Core.Licensing.Models.License;

namespace GitlabLicenseGenerator.Core.Tests.Licensing;

public sealed class LicenseFactoryTests
{
    [Fact]
    public void Create_DefaultOptions_ProducesValidMaximalUltimateLicense()
    {
        var license = LicenseFactory.Create(new LicenseGenerationOptions());

        Assert.True(LicenseValidator.IsValid(license));
        Assert.True(license.CloudLicensingEnabled);
        Assert.True(license.OfflineCloudLicensingEnabled);
        Assert.Equal("ultimate", license.Restrictions!.Plan);
        Assert.Equal(int.MaxValue, license.Restrictions.ActiveUserCount);
        Assert.False(license.Restrictions.Trial);
        Assert.True(license.Restrictions.ReconciliationCompleted);
        Assert.Equal(LicenseAddOnCatalog.AllAddOnProducts.Count - 1, license.Restrictions.AddOnProducts.Count);
        Assert.DoesNotContain("duo_amazon_q", license.Restrictions.AddOnProducts.Keys);
    }

    [Fact]
    public void Create_DefaultOptions_InjectsEveryCatalogFeature()
    {
        var license = LicenseFactory.Create(new LicenseGenerationOptions());

        foreach (var feature in LicenseFeatureCatalog.FeaturesForPlan(LicensePlanCatalog.Ultimate))
            Assert.True(license.Restrictions!.FeatureUserCounts.ContainsKey(feature));
    }

    [Fact]
    public void Create_IncludeAddOnsTrueWithoutPurchases_GeneratesOneSyntheticPurchasePerProduct()
    {
        var license = LicenseFactory.Create(new LicenseGenerationOptions { IncludeAddOns = true, UserCount = 42 });
        var roundTrip = JsonSerializer.Deserialize<License>(LicenseCodec.ToJson(license), LicenseJsonOptions.Default)!;
        var products = roundTrip.Restrictions!.AddOnProducts;

        Assert.Equal(LicenseAddOnCatalog.AllAddOnProducts.Count - 1, products.Count);
        foreach (var product in LicenseAddOnCatalog.AllAddOnProducts.Where(product => product != "duo_amazon_q"))
        {
            var purchase = Assert.Single(products[product]);
            Assert.Equal(1_000_000, purchase.Quantity);
            Assert.Equal(license.StartsAt, purchase.StartedOn);
            Assert.Equal(license.ExpiresAt, purchase.ExpiresOn);
            Assert.Equal($"poc-{product}", purchase.PurchaseXid);
            Assert.False(purchase.Trial);
        }

        var entitlements = LicenseAddOnEntitlementService.BuildActiveEntitlements(roundTrip, new DateOnly(2026, 12, 18));
        Assert.Equal(products.Count, entitlements.Count);
        Assert.Equal("duo_enterprise", LicenseAddOnEntitlementService.ResolvePreferredDuoProduct(entitlements));
    }

    [Fact]
    public void Create_ExplicitAmazonQPurchase_IncludesConfiguredPurchase()
    {
        var options = new LicenseGenerationOptions
        {
            AddOnPurchases = new Dictionary<string, List<LicenseAddOnPurchase>>(StringComparer.Ordinal)
            {
                ["duo_amazon_q"] =
                [
                    new LicenseAddOnPurchase
                    {
                        Quantity = 25,
                        StartedOn = new DateOnly(2026, 1, 1),
                        ExpiresOn = new DateOnly(2027, 1, 1),
                        PurchaseXid = "explicit-amazon-q-purchase"
                    }
                ]
            }
        };

        var license = LicenseFactory.Create(options);

        var purchase = Assert.Single(license.Restrictions!.AddOnProducts["duo_amazon_q"]);
        Assert.Equal(25, purchase.Quantity);
        Assert.Equal("explicit-amazon-q-purchase", purchase.PurchaseXid);
        var entitlements = LicenseAddOnEntitlementService.BuildActiveEntitlements(license, new DateOnly(2026, 6, 1));
        Assert.Equal("duo_amazon_q", LicenseAddOnEntitlementService.ResolvePreferredDuoProduct(entitlements));
    }

    [Fact]
    public void Create_ExcludedProduct_AllowsSelectingDuoEnterprise()
    {
        var license = LicenseFactory.Create(new LicenseGenerationOptions
        {
            ExcludedAddOnProducts = ["duo_amazon_q"]
        });

        var products = license.Restrictions!.AddOnProducts;
        Assert.DoesNotContain("duo_amazon_q", products.Keys);
        Assert.Contains("self_hosted_dap", products.Keys);
        var entitlements = LicenseAddOnEntitlementService.BuildActiveEntitlements(license, new DateOnly(2026, 12, 18));
        Assert.Equal("duo_enterprise", LicenseAddOnEntitlementService.ResolvePreferredDuoProduct(entitlements));
    }

    [Fact]
    public void Create_ExplicitPurchases_MapsAndRoundTripsPurchaseFields()
    {
        using var futureField = JsonDocument.Parse("\"kept\"");
        var purchase = new LicenseAddOnPurchase
        {
            Quantity = 10,
            StartedOn = new DateOnly(2026, 1, 1),
            ExpiresOn = new DateOnly(2027, 1, 1),
            PurchaseXid = "dap-purchase-1",
            Trial = false
        };
        purchase.UnknownFields["future_purchase"] = futureField.RootElement.Clone();
        var options = new LicenseGenerationOptions
        {
            IncludeAddOns = true,
            AddOnPurchases = new Dictionary<string, List<LicenseAddOnPurchase>>(StringComparer.Ordinal)
            {
                ["self_hosted_dap"] = [purchase]
            }
        };

        var license = LicenseFactory.Create(options);
        var roundTrip = JsonSerializer.Deserialize<License>(LicenseCodec.ToJson(license), LicenseJsonOptions.Default)!;
        var roundTrippedPurchase = Assert.Single(roundTrip.Restrictions!.AddOnProducts["self_hosted_dap"]);

        Assert.Equal(10, roundTrippedPurchase.Quantity);
        Assert.Equal(new DateOnly(2026, 1, 1), roundTrippedPurchase.StartedOn);
        Assert.Equal(new DateOnly(2027, 1, 1), roundTrippedPurchase.ExpiresOn);
        Assert.Equal("dap-purchase-1", roundTrippedPurchase.PurchaseXid);
        Assert.False(roundTrippedPurchase.Trial);
        Assert.Equal("kept", roundTrippedPurchase.UnknownFields["future_purchase"].GetString());
        Assert.Equal(LicenseAddOnCatalog.AllAddOnProducts.Count - 1, roundTrip.Restrictions.AddOnProducts.Count);
    }

    [Fact]
    public void Create_PremiumPlan_DoesNotInjectUltimateOnlyFeatures()
    {
        var license = LicenseFactory.Create(new LicenseGenerationOptions { Plan = "premium" });

        Assert.Equal("premium", license.Restrictions!.Plan);
        Assert.Contains("github_continuous_sync", license.Restrictions.FeatureUserCounts.Keys);
        Assert.DoesNotContain("skillguard", license.Restrictions.FeatureUserCounts.Keys);
    }

    [Fact]
    public void Create_IncludeAddOnsFalse_LeavesConfiguredAddOnProductsEmpty()
    {
        var license = LicenseFactory.Create(new LicenseGenerationOptions
        {
            IncludeAddOns = false,
            AddOnPurchases = new Dictionary<string, List<LicenseAddOnPurchase>>(StringComparer.Ordinal)
            {
                ["duo_pro"] =
                [
                    new LicenseAddOnPurchase
                    {
                        Quantity = 5,
                        StartedOn = new DateOnly(2026, 1, 1),
                        ExpiresOn = new DateOnly(2027, 1, 1),
                        PurchaseXid = "duo-pro-1"
                    }
                ]
            }
        });

        Assert.Empty(license.Restrictions!.AddOnProducts);
    }

    [Fact]
    public void Create_ExpireYear_SetsExpiresAtAndBlockChangesAtToAprilFirst()
    {
        var license = LicenseFactory.Create(new LicenseGenerationOptions { ExpireYear = 2100 });

        Assert.Equal(new DateOnly(2100, 4, 1), license.ExpiresAt);
        Assert.Equal(new DateOnly(2100, 4, 1), license.BlockChangesAt);
    }
}