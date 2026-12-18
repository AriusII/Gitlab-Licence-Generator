using License = GitlabLicenseGenerator.Core.Licensing.Models.License;

namespace GitlabLicenseGenerator.Core.Tests.Licensing;

public sealed class LicensePayload196CompatibilityTests
{
    private const string Payload196 = """
                                      {
                                        "version": 1,
                                        "licensee": {
                                          "Name": "Ada",
                                          "Company": "Acme",
                                          "Email": "ada@acme.test"
                                        },
                                        "issued_at": "2024-01-01",
                                        "expires_at": "2027-01-01",
                                        "notify_admins_at": "2026-12-01",
                                        "notify_users_at": "2026-12-15",
                                        "block_changes_at": "2027-01-01",
                                        "last_synced_at": "2026-12-10T00:00:00+00:00",
                                        "next_sync_at": "2027-01-10T00:00:00+00:00",
                                        "activated_at": "2024-01-10T00:00:00+00:00",
                                        "cloud_licensing_enabled": true,
                                        "offline_cloud_licensing_enabled": true,
                                        "auto_renew_enabled": true,
                                        "seat_reconciliation_enabled": true,
                                        "operational_metrics_enabled": true,
                                        "contract_overages_allowed": true,
                                        "generated_from_customers_dot": true,
                                        "generated_from_cancellation": false,
                                        "temporary_extension": true,
                                        "future_top_level": {"alpha": 1},
                                        "restrictions": {
                                          "plan": "ultimate",
                                          "active_user_count": 100,
                                          "id": "lic-1",
                                          "previous_user_count": 90,
                                          "trueup_quantity": 7,
                                          "trueup_from": "2026-01-01",
                                          "trueup_to": "2026-06-30",
                                          "trueup_period_seat_count": 93,
                                          "subscription_id": "sub-99",
                                          "subscription_name": "Acme Ultimate",
                                          "trial": true,
                                          "reconciliation_completed": false,
                                          "add_ons": {
                                            "GitLab_Auditor_User": 1
                                          },
                                          "add_on_products": {
                                            "duo_pro": [
                                              {
                                                "quantity": 30,
                                                "started_on": "2026-01-01",
                                                "expires_on": "2027-01-01",
                                                "purchase_xid": "purchase-pro-1",
                                                "trial": false,
                                                "future_purchase": "x"
                                              },
                                              {
                                                "quantity": 5,
                                                "started_on": "2026-06-01",
                                                "expires_on": "2027-06-01",
                                                "purchase_xid": "purchase-pro-2",
                                                "trial": false
                                              }
                                            ],
                                            "duo_enterprise": [
                                              {
                                                "quantity": 20,
                                                "started_on": "2026-10-01",
                                                "expires_on": "2027-10-01",
                                                "purchase_xid": "purchase-ent-1",
                                                "trial": true
                                              }
                                            ],
                                            "duo_core": [
                                              {
                                                "quantity": 15,
                                                "started_on": "2028-01-01",
                                                "expires_on": "2029-01-01",
                                                "trial": false
                                              }
                                            ]
                                          },
                                          "future_restriction": "kept",
                                          "github_continuous_sync": 100
                                        }
                                      }
                                      """;

    [Fact]
    public void Read_AndRoundTrip_196Payload_PreservesKnownAndUnknownFields()
    {
        var parsed = JsonSerializer.Deserialize<License>(Payload196, LicenseJsonOptions.Default)!;
        var roundTrip = JsonSerializer.Deserialize<License>(LicenseCodec.ToJson(parsed), LicenseJsonOptions.Default)!;

        Assert.Equal(1, roundTrip.Version);
        Assert.Equal("Ada", roundTrip.Licensee["Name"]);
        Assert.Equal(new DateOnly(2024, 1, 1), roundTrip.StartsAt);
        Assert.Equal(new DateOnly(2027, 1, 1), roundTrip.ExpiresAt);
        Assert.Equal(new DateOnly(2026, 12, 1), roundTrip.NotifyAdminsAt);
        Assert.Equal(new DateOnly(2026, 12, 15), roundTrip.NotifyUsersAt);
        Assert.Equal(new DateOnly(2027, 1, 1), roundTrip.BlockChangesAt);
        Assert.Equal(DateTimeOffset.Parse("2026-12-10T00:00:00+00:00"), roundTrip.LastSyncedAt);
        Assert.Equal(DateTimeOffset.Parse("2027-01-10T00:00:00+00:00"), roundTrip.NextSyncAt);
        Assert.Equal(DateTimeOffset.Parse("2024-01-10T00:00:00+00:00"), roundTrip.ActivatedAt);
        Assert.True(roundTrip.CloudLicensingEnabled);
        Assert.True(roundTrip.OfflineCloudLicensingEnabled);
        Assert.True(roundTrip.AutoRenewEnabled);
        Assert.True(roundTrip.SeatReconciliationEnabled);
        Assert.True(roundTrip.OperationalMetricsEnabled);
        Assert.True(roundTrip.ContractOveragesAllowed);
        Assert.True(roundTrip.GeneratedFromCustomersDot);
        Assert.False(roundTrip.GeneratedFromCancellation);
        Assert.True(roundTrip.TemporaryExtension);
        Assert.True(roundTrip.UnknownFields.ContainsKey("future_top_level"));
        Assert.NotNull(roundTrip.Restrictions);
        Assert.Equal("ultimate", roundTrip.Restrictions!.Plan);
        Assert.Equal(100, roundTrip.Restrictions.ActiveUserCount);
        Assert.Equal("lic-1", roundTrip.Restrictions.Id);
        Assert.Equal(90, roundTrip.Restrictions.PreviousUserCount);
        Assert.Equal(7, roundTrip.Restrictions.TrueupQuantity);
        Assert.Equal(new DateOnly(2026, 1, 1), roundTrip.Restrictions.TrueupFrom);
        Assert.Equal(new DateOnly(2026, 6, 30), roundTrip.Restrictions.TrueupTo);
        Assert.Equal(93, roundTrip.Restrictions.TrueupPeriodSeatCount);
        Assert.Equal("sub-99", roundTrip.Restrictions.SubscriptionId);
        Assert.Equal("Acme Ultimate", roundTrip.Restrictions.SubscriptionName);
        Assert.True(roundTrip.Restrictions.Trial);
        Assert.False(roundTrip.Restrictions.ReconciliationCompleted);
        Assert.Equal(1, roundTrip.Restrictions.AddOns["GitLab_Auditor_User"]);
        Assert.True(roundTrip.Restrictions.UnknownFields.ContainsKey("future_restriction"));
        Assert.True(roundTrip.Restrictions.AddOnProducts["duo_pro"][0].UnknownFields.ContainsKey("future_purchase"));
    }

    [Fact]
    public void BuildActiveEntitlements_ConsolidatesPurchases_AndAppliesDuoPrecedence()
    {
        var parsed = JsonSerializer.Deserialize<License>(Payload196, LicenseJsonOptions.Default)!;

        var entitlements = LicenseAddOnEntitlementService.BuildActiveEntitlements(parsed, new DateOnly(2026, 12, 18));

        Assert.Equal(2, entitlements.Count);

        var duoEnterprise = entitlements["duo_enterprise"];
        Assert.Equal(20, duoEnterprise.Quantity);
        Assert.Equal(new DateOnly(2026, 10, 1), duoEnterprise.StartedOn);
        Assert.Equal(new DateOnly(2027, 10, 1), duoEnterprise.ExpiresOn);
        Assert.Equal("purchase-ent-1", duoEnterprise.PurchaseXid);
        Assert.True(duoEnterprise.Trial);

        var duoPro = entitlements["duo_pro"];
        Assert.Equal(35, duoPro.Quantity);
        Assert.Equal(new DateOnly(2026, 1, 1), duoPro.StartedOn);
        Assert.Equal(new DateOnly(2027, 6, 1), duoPro.ExpiresOn);
        Assert.Equal("purchase-pro-1", duoPro.PurchaseXid);
        Assert.False(duoPro.Trial);

        Assert.Equal(
            LicenseAddOnEntitlementService.DuoEnterprise,
            LicenseAddOnEntitlementService.ResolvePreferredDuoProduct(entitlements));
    }

    [Fact]
    public void BuildActiveEntitlements_EmptyOutsideActiveWindow()
    {
        var parsed = JsonSerializer.Deserialize<License>(Payload196, LicenseJsonOptions.Default)!;

        var entitlements = LicenseAddOnEntitlementService.BuildActiveEntitlements(parsed, new DateOnly(2030, 1, 1));

        Assert.Empty(entitlements);
        Assert.Null(LicenseAddOnEntitlementService.ResolvePreferredDuoProduct(entitlements));
    }

    [Fact]
    public void ResolvePreferredDuoProduct_AmazonQOutranksEnterpriseAndPro()
    {
        var parsed = JsonSerializer.Deserialize<License>(Payload196, LicenseJsonOptions.Default)!;
        parsed.Restrictions!.AddOnProducts["duo_amazon_q"] =
        [
            new LicenseAddOnPurchase
            {
                Quantity = 8,
                StartedOn = new DateOnly(2026, 1, 1),
                ExpiresOn = new DateOnly(2027, 1, 1),
                PurchaseXid = "purchase-amazon-q-1"
            }
        ];

        var entitlements = LicenseAddOnEntitlementService.BuildActiveEntitlements(parsed, new DateOnly(2026, 12, 18));

        Assert.Equal(
            LicenseAddOnEntitlementService.DuoAmazonQ,
            LicenseAddOnEntitlementService.ResolvePreferredDuoProduct(entitlements));
    }

    [Fact]
    public void Catalog_TracksOfficial197AddOnsAndFeatures()
    {
        var addOns = LicenseAddOnCatalog.AllAddOnProducts;

        Assert.Contains("duo_pro", (IEnumerable<string>)addOns);
        Assert.Contains("duo_enterprise", (IEnumerable<string>)addOns);
        Assert.Contains("duo_amazon_q", (IEnumerable<string>)addOns);
        Assert.Contains("duo_core", (IEnumerable<string>)addOns);
        Assert.Contains("self_hosted_dap", (IEnumerable<string>)addOns);
        Assert.Contains("gitlab_credits", (IEnumerable<string>)addOns);
        Assert.Contains("secrets_manager", (IEnumerable<string>)addOns);
        Assert.Contains("flex_offline", (IEnumerable<string>)addOns);
        Assert.Contains("orbit_promo", (IEnumerable<string>)addOns);
        Assert.DoesNotContain("work_item_association_enforcement", LicenseFeatureCatalog.FeaturesForPlan("premium"));
        Assert.DoesNotContain("workforce_hierarchies", LicenseFeatureCatalog.FeaturesForPlan("starter"));
        Assert.DoesNotContain("workforce_hierarchies", LicenseFeatureCatalog.FeaturesForPlan("premium"));
        Assert.Contains("workforce_hierarchies", LicenseFeatureCatalog.FeaturesForPlan("ultimate"));
    }

    [Fact]
    public void FeaturesForPlan_CannotMutateSharedCatalog()
    {
        var features = LicenseFeatureCatalog.FeaturesForPlan("ultimate");
        var original = features[0];

        var list = Assert.IsAssignableFrom<IList<string>>(features);
        Assert.Throws<NotSupportedException>(() => list[0] = "altered");
        Assert.Equal(original, LicenseFeatureCatalog.FeaturesForPlan("ultimate")[0]);
    }
}