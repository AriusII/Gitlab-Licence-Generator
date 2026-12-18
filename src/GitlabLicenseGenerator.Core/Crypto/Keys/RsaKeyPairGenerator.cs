namespace GitlabLicenseGenerator.Core.Crypto.Keys;

/// <summary>Generates the RSA key pair GitLab uses to encrypt/decrypt license files.</summary>
public static class RsaKeyPairGenerator
{
    public const int KeySizeBits = 2048;

    /// <summary>Generates a fresh RSA-2048 key pair and writes it as PEM. Refuses to overwrite existing files.</summary>
    public static void GenerateAndSave(string publicKeyPath, string privateKeyPath)
    {
        if (File.Exists(publicKeyPath) || File.Exists(privateKeyPath))
            throw new InvalidOperationException("key pair already exists");

        var fullPublicPath = Path.GetFullPath(publicKeyPath);
        var fullPrivatePath = Path.GetFullPath(privateKeyPath);
        var publicDirectory = Path.GetDirectoryName(fullPublicPath);
        var privateDirectory = Path.GetDirectoryName(fullPrivatePath);

        if (!string.IsNullOrEmpty(publicDirectory)) Directory.CreateDirectory(publicDirectory);
        if (!string.IsNullOrEmpty(privateDirectory)) Directory.CreateDirectory(privateDirectory);

        var tempPublicPath = $"{fullPublicPath}.{Guid.NewGuid():N}.tmp";
        var tempPrivatePath = $"{fullPrivatePath}.{Guid.NewGuid():N}.tmp";

        using var rsa = RSA.Create(KeySizeBits);
        try
        {
            WriteTextFile(tempPrivatePath, rsa.ExportRSAPrivateKeyPem() + "\n");
            WriteTextFile(tempPublicPath, rsa.ExportSubjectPublicKeyInfoPem() + "\n");

            PromoteNewFile(tempPrivatePath, fullPrivatePath);
            tempPrivatePath = string.Empty;
            PromoteNewFile(tempPublicPath, fullPublicPath);
            tempPublicPath = string.Empty;

            TrySetPrivateKeyPermissions(fullPrivatePath);
        }
        finally
        {
            DeleteIfExists(tempPublicPath);
            DeleteIfExists(tempPrivatePath);
        }
    }

    private static void WriteTextFile(string path, string content)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        writer.Write(content);
    }

    private static void PromoteNewFile(string sourcePath, string destinationPath)
    {
        if (File.Exists(destinationPath))
            throw new InvalidOperationException("key pair already exists");

        File.Move(sourcePath, destinationPath, false);
    }

    private static void TrySetPrivateKeyPermissions(string privateKeyPath)
    {
        if (OperatingSystem.IsWindows()) return;
        File.SetUnixFileMode(privateKeyPath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
    }

    private static void DeleteIfExists(string path)
    {
        if (!string.IsNullOrEmpty(path) && File.Exists(path)) File.Delete(path);
    }
}