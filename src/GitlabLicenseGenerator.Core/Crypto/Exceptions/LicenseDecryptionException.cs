namespace GitlabLicenseGenerator.Core.Crypto.Exceptions;

public sealed class LicenseDecryptionException : LicenseEncryptionException
{
    public LicenseDecryptionException(string message) : base(message)
    {
    }

    public LicenseDecryptionException(string message, Exception innerException) : base(message, innerException)
    {
    }
}