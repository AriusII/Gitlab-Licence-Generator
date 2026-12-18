using GitlabLicenseGenerator.Core.Crypto.Abstractions;

namespace GitlabLicenseGenerator.Core.Crypto.Exceptions;

public abstract class LicenseEncryptionException : Exception
{
    protected LicenseEncryptionException(string message) : base(message)
    {
    }

    protected LicenseEncryptionException(string message, Exception innerException) : base(message, innerException)
    {
    }
}