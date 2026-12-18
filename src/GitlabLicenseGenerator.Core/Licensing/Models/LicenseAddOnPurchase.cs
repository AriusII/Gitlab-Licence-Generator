namespace GitlabLicenseGenerator.Core.Licensing.Models;

public sealed class LicenseAddOnPurchase
{
    public int Quantity { get; set; }

    public DateOnly? StartedOn { get; set; }

    public DateOnly? ExpiresOn { get; set; }

    public string? PurchaseXid { get; set; }

    public bool Trial { get; set; }

    public Dictionary<string, JsonElement> UnknownFields { get; } = [with(StringComparer.Ordinal)];
}