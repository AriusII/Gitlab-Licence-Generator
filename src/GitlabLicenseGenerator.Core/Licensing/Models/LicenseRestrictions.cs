namespace GitlabLicenseGenerator.Core.Licensing.Models;

public sealed class LicenseRestrictions
{
    public required string Plan { get; set; }

    public required int ActiveUserCount { get; set; }

    public string? Id { get; set; }
    public int? PreviousUserCount { get; set; }
    public int? TrueupQuantity { get; set; }
    public DateOnly? TrueupFrom { get; set; }
    public DateOnly? TrueupTo { get; set; }
    public int? TrueupPeriodSeatCount { get; set; }
    public string? SubscriptionId { get; set; }
    public string? SubscriptionName { get; set; }

    public Dictionary<string, int> FeatureUserCounts { get; init; } = [with(StringComparer.Ordinal)];

    public bool Trial { get; set; }

    public bool ReconciliationCompleted { get; set; } = true;

    public Dictionary<string, int> AddOns { get; init; } = [with(StringComparer.Ordinal)];

    public Dictionary<string, List<LicenseAddOnPurchase>> AddOnProducts { get; init; } = [with(StringComparer.Ordinal)];

    public Dictionary<string, JsonElement> UnknownFields { get; } = [with(StringComparer.Ordinal)];

    public int Count => 2 + FeatureUserCounts.Count;
}