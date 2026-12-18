namespace GitlabLicenseGenerator.Core.Licensing.Models;

public sealed class License
{
    public int Version { get; init; } = 1;

    public Dictionary<string, string> Licensee { get; set; } = [with(StringComparer.Ordinal)];

    public DateOnly? StartsAt { get; set; }

    public DateOnly? ExpiresAt { get; set; }
    public DateOnly? NotifyAdminsAt { get; set; }
    public DateOnly? NotifyUsersAt { get; set; }
    public DateOnly? BlockChangesAt { get; set; }

    public DateTimeOffset? NextSyncAt { get; set; }

    public DateTimeOffset? LastSyncedAt { get; set; }

    public DateTimeOffset? ActivatedAt { get; set; }

    public bool CloudLicensingEnabled { get; set; }
    public bool OfflineCloudLicensingEnabled { get; set; }
    public bool AutoRenewEnabled { get; set; }
    public bool SeatReconciliationEnabled { get; set; }
    public bool OperationalMetricsEnabled { get; set; }

    public bool ContractOveragesAllowed { get; set; } = true;

    public bool GeneratedFromCustomersDot { get; set; }
    public bool GeneratedFromCancellation { get; set; }
    public bool TemporaryExtension { get; set; }

    public LicenseRestrictions? Restrictions { get; set; }

    public Dictionary<string, JsonElement> UnknownFields { get; } = [with(StringComparer.Ordinal)];

    public bool WillExpire => ExpiresAt is not null;
    public bool WillNotifyAdmins => NotifyAdminsAt is not null;
    public bool WillNotifyUsers => NotifyUsersAt is not null;
    public bool WillBlockChanges => BlockChangesAt is not null;
    public bool WillSync => NextSyncAt is not null;
    public bool Activated => ActivatedAt is not null;

    public bool Expired => WillExpire && DateOnly.FromDateTime(DateTime.Today) >= ExpiresAt!.Value;
    public bool NotifyAdmins => WillNotifyAdmins && DateOnly.FromDateTime(DateTime.Today) >= NotifyAdminsAt!.Value;
    public bool NotifyUsers => WillNotifyUsers && DateOnly.FromDateTime(DateTime.Today) >= NotifyUsersAt!.Value;
    public bool BlockChanges => WillBlockChanges && DateOnly.FromDateTime(DateTime.Today) >= BlockChangesAt!.Value;

    public bool Restricted => Restrictions is not null && Restrictions.Count >= 1;

    public bool GlTeamLicense =>
        LicenseeValue("Company").Contains("gitlab", StringComparison.OrdinalIgnoreCase)
        && LicenseeValue("Email").EndsWith("@gitlab.com", StringComparison.Ordinal);

    public bool JhTeamLicense =>
        LicenseeValue("Company").Contains("gitlab", StringComparison.OrdinalIgnoreCase)
        && LicenseeValue("Email").EndsWith("@jihulab.com", StringComparison.Ordinal);

    private string LicenseeValue(string key)
    {
        return Licensee.TryGetValue(key, out var value) ? value : string.Empty;
    }
}