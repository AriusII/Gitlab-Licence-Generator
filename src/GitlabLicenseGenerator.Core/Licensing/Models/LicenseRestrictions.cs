namespace GitlabLicenseGenerator.Core.Licensing.Models;

public sealed class LicenseRestrictions
{
    public required string Plan { get; set; }

    public required int ActiveUserCount
    {
        get;
        set
        {
            field = value;
            WriteActiveUserCount = true;
            ActiveUserCountIsNull = false;
        }
    }

    public int? ActiveUserCountOrNull => WriteActiveUserCount && !ActiveUserCountIsNull ? ActiveUserCount : null;

    internal bool WriteActiveUserCount { get; set; } = true;
    internal bool ActiveUserCountIsNull { get; set; }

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

    public bool ReconciliationCompleted
    {
        get;
        set
        {
            field = value;
            WriteReconciliationCompleted = true;
            ReconciliationCompletedIsNull = false;
        }
    } = true;

    public bool? ReconciliationCompletedOrNull =>
        WriteReconciliationCompleted && !ReconciliationCompletedIsNull ? ReconciliationCompleted : null;

    internal bool WriteReconciliationCompleted { get; set; } = true;
    internal bool ReconciliationCompletedIsNull { get; set; }

    public Dictionary<string, int> AddOns { get; init; } = [with(StringComparer.Ordinal)];

    public Dictionary<string, List<LicenseAddOnPurchase>> AddOnProducts { get; init; } = [with(StringComparer.Ordinal)];

    public Dictionary<string, JsonElement> UnknownFields { get; } = [with(StringComparer.Ordinal)];

    public int Count => 2 + FeatureUserCounts.Count;
}