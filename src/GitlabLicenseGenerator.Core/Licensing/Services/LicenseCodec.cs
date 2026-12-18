using GitlabLicenseGenerator.Core.Crypto.Abstractions;
using GitlabLicenseGenerator.Core.Crypto.Exceptions;
using GitlabLicenseGenerator.Core.Crypto.Services;
using GitlabLicenseGenerator.Core.Licensing.Configuration;
using GitlabLicenseGenerator.Core.Licensing.Models;
using LicenseBoundary = GitlabLicenseGenerator.Core.Crypto.Serialization.LicenseBoundary;

namespace GitlabLicenseGenerator.Core.Licensing.Services;

public static class LicenseCodec
{
    private static readonly BouncyCastleLicenseEncryptor DefaultEncryptor = new();

    public static string Export(License license, RSA privateKey, ILicenseEncryptor? encryptor = null)
    {
        LicenseValidator.ValidateOrThrow(license);
        var json = ToJson(license);
        return (encryptor ?? DefaultEncryptor).Encrypt(json, privateKey);
    }

    public static License Import(string licenseFileContents, RSA publicKey, ILicenseEncryptor? encryptor = null)
    {
        var boundaryStripped = LicenseBoundary.RemoveBoundary(licenseFileContents);
        var json = (encryptor ?? DefaultEncryptor).Decrypt(boundaryStripped, publicKey);

        try
        {
            return JsonSerializer.Deserialize<License>(json, LicenseJsonOptions.Default)
                   ?? throw new LicenseDecryptionException("License data is invalid JSON.");
        }
        catch (JsonException ex)
        {
            throw new LicenseDecryptionException("License data is invalid JSON.", ex);
        }
    }

    public static string ToJson(License license, bool indented = false)
    {
        return JsonSerializer.Serialize(license, indented ? LicenseJsonOptions.Indented : LicenseJsonOptions.Default);
    }
}