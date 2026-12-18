namespace GitlabLicenseGenerator.Core.Licensing.Catalogs;

/// <summary>
///     Add-on names GitLab EE reads from restrictions.add_on_products (the "name_in_license" of each
///     ee/app/services/gitlab_subscriptions/add_on_purchases/self_managed/license_add_ons/*.rb class).
///     This is the modern, seat-based mechanism for GitLab Duo and other paid add-ons — distinct from
///     and superseding the legacy restrictions.add_ons hash. It only takes effect on an "offline cloud
///     license" (License.CloudLicensingEnabled and License.OfflineCloudLicensingEnabled both true,
///     which this generator always sets) — see GitlabSubscriptions::UploadLicenseService#update_add_on_purchases.
/// </summary>
public static class LicenseAddOnCatalog
{
    /// <summary>
    ///     Modern restrictions.add_on_products keys for self-managed licenses, based on
    ///     ee/app/services/gitlab_subscriptions/add_on_purchases/self_managed/license_add_ons/*.rb.
    ///     duo_pro is GitLab Duo Pro (internal add-on record name "code_suggestions" — "duo_pro" is
    ///     the license-facing key).
    /// </summary>
    public static readonly IReadOnlyList<string> AllAddOnProducts =
    [
        "duo_pro",
        "duo_enterprise",
        "duo_amazon_q",
        "duo_core",
        "self_hosted_dap",
        "gitlab_credits",
        "secrets_manager",
        "flex_offline",
        "orbit_promo"
    ];

    /// <summary>
    ///     Legacy pre-plan add-on codes that older GitLab checks can still read from restrictions.add_ons
    ///     (see ee/app/models/gitlab_subscriptions/features.rb::FEATURES_FOR_ADD_ONS).
    /// </summary>
    public static readonly IReadOnlyDictionary<string, int> LegacyAddOns =
        new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["GitLab_Auditor_User"] = 1,
            ["GitLab_FileLocks"] = 1,
            ["GitLab_Geo"] = 1
        };
}