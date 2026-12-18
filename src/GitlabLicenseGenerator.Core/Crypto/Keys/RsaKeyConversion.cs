using GitlabLicenseGenerator.Core.Crypto.Exceptions;

namespace GitlabLicenseGenerator.Core.Crypto.Keys;

internal static class RsaKeyConversion
{
    public static RsaKeyParameters ToBouncyCastlePublicKey(RSA rsa)
    {
        var parameters = rsa.ExportParameters(false);
        return new RsaKeyParameters(
            false,
            new BigInteger(1, parameters.Modulus!),
            new BigInteger(1, parameters.Exponent!));
    }

    public static RsaPrivateCrtKeyParameters ToBouncyCastlePrivateKey(RSA rsa)
    {
        RSAParameters parameters;
        try
        {
            parameters = rsa.ExportParameters(true);
        }
        catch (CryptographicException ex)
        {
            throw new LicenseKeyException("Provided key is not a private key.", ex);
        }

        return new RsaPrivateCrtKeyParameters(
            new BigInteger(1, parameters.Modulus!),
            new BigInteger(1, parameters.Exponent!),
            new BigInteger(1, parameters.D!),
            new BigInteger(1, parameters.P!),
            new BigInteger(1, parameters.Q!),
            new BigInteger(1, parameters.DP!),
            new BigInteger(1, parameters.DQ!),
            new BigInteger(1, parameters.InverseQ!));
    }
}