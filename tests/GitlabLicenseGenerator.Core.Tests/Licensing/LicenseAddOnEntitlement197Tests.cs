namespace GitlabLicenseGenerator.Core.Tests.Licensing;

public sealed class LicenseAddOnEntitlement197Tests
{
    private static readonly DateOnly AsOf = new(2026, 12, 18);

    [Fact]
    public void BuildActiveEntitlements_AggregatesAllActivePurchasesBeforeChoosingPreferredProduct()
    {
        var restrictions = Restrictions();
        restrictions.AddOnProducts["duo_amazon_q"] =
        [
            Purchase(5, new(2026, 5, 1), new(2027, 1, 1), "test-xid", true),
            Purchase(-5, new(2026, 1, 1), new(2027, 6, 1), null, false),
            Purchase(0, new(2025, 1, 1), new(2028, 1, 1), null, true)
        ];
        restrictions.AddOnProducts["duo_enterprise"] = [Purchase(2, AsOf, new(2027, 1, 1))];

        var entitlements = LicenseAddOnEntitlementService.BuildActiveEntitlements(restrictions, AsOf);
        var amazonQ = entitlements["duo_amazon_q"];

        Assert.Equal(0, amazonQ.Quantity);
        Assert.Equal(new DateOnly(2025, 1, 1), amazonQ.StartedOn);
        Assert.Equal(new DateOnly(2028, 1, 1), amazonQ.ExpiresOn);
        Assert.Equal("test-xid", amazonQ.PurchaseXid);
        Assert.False(amazonQ.Trial);
        Assert.Equal("duo_enterprise", LicenseAddOnEntitlementService.ResolvePreferredDuoProduct(entitlements));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void BuildActiveEntitlements_PreservesNonPositiveActiveTotals(int quantity)
    {
        var restrictions = Restrictions();
        restrictions.AddOnProducts["duo_pro"] = [Purchase(quantity, AsOf, new(2027, 1, 1))];

        var entitlements = LicenseAddOnEntitlementService.BuildActiveEntitlements(restrictions, AsOf);

        Assert.Equal(quantity, entitlements["duo_pro"].Quantity);
        Assert.Null(LicenseAddOnEntitlementService.ResolvePreferredDuoProduct(entitlements));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void BuildActiveEntitlements_UsesFirstNonNullPurchaseXidEvenWhenBlank(string xid)
    {
        var restrictions = Restrictions();
        restrictions.AddOnProducts["duo_pro"] =
        [
            Purchase(1, AsOf, new(2027, 1, 1)),
            Purchase(1, AsOf, new(2027, 1, 1), xid),
            Purchase(1, AsOf, new(2027, 1, 1), "test-later-xid")
        ];

        var entitlements = LicenseAddOnEntitlementService.BuildActiveEntitlements(restrictions, AsOf);

        Assert.Equal(xid, entitlements["duo_pro"].PurchaseXid);
    }

    [Fact]
    public void BuildActiveEntitlements_IgnoresAliasAndUnknownProductsButKeepsCatalogProducts()
    {
        var restrictions = Restrictions();
        foreach (var name in LicenseAddOnCatalog.AllAddOnProducts)
            restrictions.AddOnProducts[name] = [Purchase(1, AsOf, new(2027, 1, 1))];
        restrictions.AddOnProducts["code_suggestions"] = [Purchase(7, AsOf, new(2027, 1, 1))];
        restrictions.AddOnProducts["unknown_product"] = [Purchase(8, AsOf, new(2027, 1, 1))];
        restrictions.AddOnProducts["DUO_PRO"] = [Purchase(9, AsOf, new(2027, 1, 1))];

        var entitlements = LicenseAddOnEntitlementService.BuildActiveEntitlements(restrictions, AsOf);

        Assert.Equal(LicenseAddOnCatalog.AllAddOnProducts.Count, entitlements.Count);
        foreach (var name in LicenseAddOnCatalog.AllAddOnProducts)
            Assert.Equal(1, entitlements[name].Quantity);
        Assert.DoesNotContain("code_suggestions", entitlements.Keys);
        Assert.DoesNotContain("unknown_product", entitlements.Keys);
        Assert.DoesNotContain("DUO_PRO", entitlements.Keys);
    }

    [Fact]
    public void ResolvePreferredDuoProduct_DoesNotTreatInternalNameAsLicenseKey()
    {
        var entitlements = new Dictionary<string, LicenseAddOnEntitlement>(StringComparer.Ordinal)
        {
            ["code_suggestions"] = new() { Name = "code_suggestions", Quantity = 10, Trial = false }
        };

        Assert.Null(LicenseAddOnEntitlementService.ResolvePreferredDuoProduct(entitlements));
    }

    [Theory]
    [InlineData(1, 1, 1, "duo_amazon_q")]
    [InlineData(0, 1, 1, "duo_enterprise")]
    [InlineData(-1, 0, 1, "duo_pro")]
    [InlineData(0, -1, 0, null)]
    public void ResolvePreferredDuoProduct_UsesPositiveAggregatedQuantityInPrecedenceOrder(
        int amazonQ, int enterprise, int pro, string? expected)
    {
        var restrictions = Restrictions();
        restrictions.AddOnProducts["duo_amazon_q"] = [Purchase(amazonQ, AsOf, new(2027, 1, 1))];
        restrictions.AddOnProducts["duo_enterprise"] = [Purchase(enterprise, AsOf, new(2027, 1, 1))];
        restrictions.AddOnProducts["duo_pro"] = [Purchase(pro, AsOf, new(2027, 1, 1))];

        var entitlements = LicenseAddOnEntitlementService.BuildActiveEntitlements(restrictions, AsOf);

        Assert.Equal(expected, LicenseAddOnEntitlementService.ResolvePreferredDuoProduct(entitlements));
    }

    [Fact]
    public void BuildActiveEntitlements_OmitsProductsWithoutActivePurchases()
    {
        var restrictions = Restrictions();
        restrictions.AddOnProducts["duo_pro"] = [Purchase(1, new(2026, 1, 1), AsOf)];
        restrictions.AddOnProducts["duo_enterprise"] = [];

        Assert.Empty(LicenseAddOnEntitlementService.BuildActiveEntitlements(restrictions, AsOf));
        Assert.Empty(LicenseAddOnEntitlementService.BuildActiveEntitlements((LicenseRestrictions?)null, AsOf));
    }

    [Fact]
    public void BuildActiveEntitlements_UsesStartInclusiveEndExclusiveAndRequiresDates()
    {
        var restrictions = Restrictions();
        restrictions.AddOnProducts["duo_pro"] =
        [
            Purchase(1, AsOf, new(2027, 1, 1), trial: true),
            Purchase(10, new(2026, 1, 1), AsOf),
            Purchase(10, AsOf.AddDays(1), new(2027, 1, 1)),
            Purchase(10, null, new(2027, 1, 1)),
            Purchase(10, new(2026, 1, 1), null)
        ];

        var entitlements = LicenseAddOnEntitlementService.BuildActiveEntitlements(restrictions, AsOf);

        Assert.Equal(1, entitlements["duo_pro"].Quantity);
        Assert.True(entitlements["duo_pro"].Trial);
        Assert.Null(entitlements["duo_pro"].PurchaseXid);
    }

    private static LicenseRestrictions Restrictions()
    {
        return new LicenseRestrictions { Plan = "ultimate", ActiveUserCount = 1 };
    }

    private static LicenseAddOnPurchase Purchase(
        int quantity,
        DateOnly? startedOn,
        DateOnly? expiresOn,
        string? purchaseXid = null,
        bool trial = false)
    {
        return new LicenseAddOnPurchase
        {
            Quantity = quantity,
            StartedOn = startedOn,
            ExpiresOn = expiresOn,
            PurchaseXid = purchaseXid,
            Trial = trial
        };
    }
}