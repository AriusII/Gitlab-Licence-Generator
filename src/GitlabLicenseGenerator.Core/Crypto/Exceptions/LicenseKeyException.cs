namespace GitlabLicenseGenerator.Core.Crypto.Exceptions;

public sealed class LicenseKeyException(string message, Exception innerException)
    : LicenseEncryptionException(message, innerException);