namespace GitlabLicenseGenerator.Core.Licensing.Services;

public sealed class LicenseValidationException(IReadOnlyList<string> errors)
    : Exception("License is invalid: " + string.Join("; ", errors))
{
    public IReadOnlyList<string> Errors { get; } = errors;
}