namespace GitlabLicenseGenerator.Core.Licensing.Models;

public sealed class LicenseAddOnEntitlement
{
    public required string Name { get; init; }

    public required int Quantity { get; init; }

    public DateOnly? StartedOn { get; init; }

    public DateOnly? ExpiresOn { get; init; }

    public string? PurchaseXid { get; init; }

    public required bool Trial { get; init; }
}
