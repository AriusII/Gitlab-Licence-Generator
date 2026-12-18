namespace GitlabLicenseGenerator.Core.Crypto.Keys;

public static class RsaKeyPairGenerator
{
    public const int KeySizeBits = 2048;

    public static void GenerateAndSave(string publicKeyPath, string privateKeyPath)
    {
        if (File.Exists(publicKeyPath) || File.Exists(privateKeyPath))
            throw new InvalidOperationException("key pair already exists");

        using var rsa = RSA.Create(KeySizeBits);
        File.WriteAllText(privateKeyPath, rsa.ExportRSAPrivateKeyPem() + "\n");
        File.WriteAllText(publicKeyPath, rsa.ExportSubjectPublicKeyInfoPem() + "\n");
    }
}