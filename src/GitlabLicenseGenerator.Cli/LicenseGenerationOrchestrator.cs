using GitlabLicenseGenerator.Core.Licensing.Catalogs;

namespace GitlabLicenseGenerator.Cli;

internal sealed class LicenseGenerationOrchestrator
{
    public static LicenseGenerationExitCode Generate(LicenseGenerationOptions options, TextWriter output,
        TextWriter error)
    {
        try
        {
            var validationErrors = ValidateOptions(options);
            if (validationErrors.Count > 0)
            {
                error.WriteLine("[!] invalid configuration:");
                foreach (var validationError in validationErrors) error.WriteLine($"[!]   - {validationError}");
                return LicenseGenerationExitCode.InvalidConfiguration;
            }

            var publicKeyPath = Path.GetFullPath(options.PublicKeyPath);
            var privateKeyPath = Path.GetFullPath(options.PrivateKeyPath);
            var outputPath = Path.GetFullPath(options.OutputPath);
            var plainLicensePath = string.IsNullOrWhiteSpace(options.PlainLicensePath)
                ? null
                : Path.GetFullPath(options.PlainLicensePath);

            var keyStateExitCode = EnsureKeyPair(options, publicKeyPath, privateKeyPath, output, error);
            if (keyStateExitCode is not null) return keyStateExitCode.Value;

            using var privateKey = RSA.Create();
            try
            {
                privateKey.ImportFromPem(File.ReadAllText(privateKeyPath));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CryptographicException
                                           or ArgumentException)
            {
                error.WriteLine($"[!] failed to load private key from {privateKeyPath}: {ex.Message}");
                return LicenseGenerationExitCode.KeyLoadFailed;
            }

            try
            {
                using var publicKey = RSA.Create();
                publicKey.ImportFromPem(File.ReadAllText(publicKeyPath));
                if (!publicKey.ExportSubjectPublicKeyInfo().AsSpan()
                        .SequenceEqual(privateKey.ExportSubjectPublicKeyInfo()))
                {
                    error.WriteLine("[!] public and private keys do not belong to the same RSA key pair.");
                    return LicenseGenerationExitCode.KeyLoadFailed;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CryptographicException
                                           or ArgumentException)
            {
                error.WriteLine($"[!] failed to load public key from {publicKeyPath}: {ex.Message}");
                return LicenseGenerationExitCode.KeyLoadFailed;
            }

            if (!TryCopyPublicKeyToOutput(publicKeyPath, outputPath, output, error, out var copyPublicKeyCode))
                return copyPublicKeyCode;

            output.WriteLine(
                $"[*] building a {options.Plan} license for {options.Name} <{options.Email}> ({options.Company})...");
            if (!options.IncludeAddOns)
                output.WriteLine("[*] add-on purchases are disabled; set License__IncludeAddOns=true to include them.");
            var license = LicenseFactory.Create(options);

            if (license.Restrictions is { } restrictions)
            {
                var entitlements = LicenseAddOnEntitlementService.BuildActiveEntitlements(restrictions);
                var preferredDuo = LicenseAddOnEntitlementService.ResolvePreferredDuoProduct(entitlements);
                if (preferredDuo is not null)
                    output.WriteLine($"[*] predicted exclusive Duo selection: {preferredDuo} (provisioning depends on GitLab).");
            }

            output.WriteLine("[*] validating license...");
            var errors = LicenseValidator.Validate(license);
            if (errors.Count > 0)
            {
                error.WriteLine("[!] license validation failed:");
                foreach (var validationError in errors) error.WriteLine($"[!]   - {validationError}");
                return LicenseGenerationExitCode.ValidationFailed;
            }

            if (!string.IsNullOrWhiteSpace(plainLicensePath))
            {
                if (!TryWriteFileAtomically(plainLicensePath!, LicenseCodec.ToJson(license, true), error,
                        out var plainWriteCode))
                    return plainWriteCode;
                output.WriteLine($"[*] wrote plaintext license to {plainLicensePath}");
            }

            var exported = LicenseCodec.Export(license, privateKey);
            if (!TryWriteFileAtomically(outputPath, exported, error, out var writeCode))
                return writeCode;

            output.WriteLine($"[*] wrote license to {outputPath}");
            output.WriteLine();
            output.WriteLine("[*] done. To activate this license on your own GitLab EE instance:");
            output.WriteLine($"[*]   1. Replace GitLab's license encryption public key with {publicKeyPath}");
            output.WriteLine("[*]      (in your docker-compose/container setup, mount or copy it to");
            output.WriteLine("[*]      /opt/gitlab/embedded/service/gitlab-rails/.license_encryption_key.pub,");
            output.WriteLine("[*]      then run `gitlab-ctl reconfigure && gitlab-ctl restart`.)");
            output.WriteLine(
                $"[*]   2. In GitLab, go to Admin Area > Settings > General > \"Add License\" and upload {outputPath}");

            return LicenseGenerationExitCode.Success;
        }
        catch (LicenseEncryptionException ex)
        {
            error.WriteLine($"[!] cryptography failure: {ex.Message}");
            return LicenseGenerationExitCode.CryptoFailure;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            error.WriteLine($"[!] filesystem failure: {ex.Message}");
            return LicenseGenerationExitCode.FileSystemFailure;
        }
        catch (Exception ex)
        {
            error.WriteLine($"[!] unexpected failure: {ex.Message}");
            return LicenseGenerationExitCode.UnexpectedFailure;
        }
    }

    private static List<string> ValidateOptions(LicenseGenerationOptions options)
    {
        List<string> errors = [];
        if (string.IsNullOrWhiteSpace(options.PublicKeyPath))
            errors.Add("License:PublicKeyPath must not be empty.");
        if (string.IsNullOrWhiteSpace(options.PrivateKeyPath))
            errors.Add("License:PrivateKeyPath must not be empty.");
        if (string.IsNullOrWhiteSpace(options.OutputPath))
            errors.Add("License:OutputPath must not be empty.");

        if (options.ExcludedAddOnProducts is not null)
            foreach (var product in options.ExcludedAddOnProducts)
                if (string.IsNullOrEmpty(product) || !LicenseAddOnCatalog.AllAddOnProducts.Contains(product))
                    errors.Add($"License:ExcludedAddOnProducts contains unsupported product '{product}'.");

        if (options.AddOnPurchases is not null)
            foreach (var (product, purchases) in options.AddOnPurchases)
            {
                if (!LicenseAddOnCatalog.AllAddOnProducts.Contains(product))
                    errors.Add($"License:AddOnPurchases contains unsupported product '{product}'.");

                if (purchases is null || purchases.Count == 0)
                {
                    errors.Add($"License:AddOnPurchases:{product} must contain at least one purchase.");
                    continue;
                }

                for (var index = 0; index < purchases.Count; index++)
                {
                    var purchase = purchases[index];
                    if (purchase is null)
                    {
                        errors.Add($"License:AddOnPurchases:{product}[{index}] must not be null.");
                        continue;
                    }

                    var purchasePath = $"License:AddOnPurchases:{product}[{index}]";
                    if (purchase.Quantity <= 0)
                        errors.Add($"{purchasePath}:Quantity must be greater than zero.");
                    if (purchase.StartedOn is null || purchase.ExpiresOn is null
                                                   || purchase.ExpiresOn <= purchase.StartedOn)
                        errors.Add($"{purchasePath} must have dates with ExpiresOn after StartedOn.");
                    if (string.IsNullOrWhiteSpace(purchase.PurchaseXid))
                        errors.Add($"{purchasePath}:PurchaseXid must not be empty.");
                    else if (purchase.PurchaseXid.EnumerateRunes().Count() > 255)
                        errors.Add($"{purchasePath}:PurchaseXid must not exceed 255 characters.");
                }
            }

        if (errors.Count > 0) return errors;

        var publicKeyPath = Path.GetFullPath(options.PublicKeyPath);
        var privateKeyPath = Path.GetFullPath(options.PrivateKeyPath);
        var outputPath = Path.GetFullPath(options.OutputPath);
        var plainLicensePath = string.IsNullOrWhiteSpace(options.PlainLicensePath)
            ? null
            : Path.GetFullPath(options.PlainLicensePath);

        if (string.Equals(publicKeyPath, privateKeyPath, StringComparison.OrdinalIgnoreCase))
            errors.Add("License:PublicKeyPath and License:PrivateKeyPath must be different files.");
        if (string.Equals(outputPath, publicKeyPath, StringComparison.OrdinalIgnoreCase)
            || string.Equals(outputPath, privateKeyPath, StringComparison.OrdinalIgnoreCase))
            errors.Add("License:OutputPath must not overwrite key files.");
        if (plainLicensePath is not null
            && (string.Equals(plainLicensePath, publicKeyPath, StringComparison.OrdinalIgnoreCase)
                || string.Equals(plainLicensePath, privateKeyPath, StringComparison.OrdinalIgnoreCase)))
            errors.Add("License:PlainLicensePath must not overwrite key files.");

        var publicKeyDestination = Path.Combine(Path.GetDirectoryName(outputPath)!, Path.GetFileName(publicKeyPath));
        if (string.Equals(publicKeyDestination, privateKeyPath, StringComparison.OrdinalIgnoreCase))
            errors.Add("The copied public key must not overwrite the private key.");
        if (string.Equals(publicKeyDestination, outputPath, StringComparison.OrdinalIgnoreCase))
            errors.Add("License:OutputPath must not overwrite the copied public key.");
        if (plainLicensePath is not null
            && string.Equals(plainLicensePath, publicKeyDestination, StringComparison.OrdinalIgnoreCase))
            errors.Add("License:PlainLicensePath must not overwrite the copied public key.");
        if (plainLicensePath is not null && string.Equals(plainLicensePath, outputPath, StringComparison.OrdinalIgnoreCase))
            errors.Add("License:PlainLicensePath and License:OutputPath must be different files.");

        return errors;
    }

    private static LicenseGenerationExitCode? EnsureKeyPair(
        LicenseGenerationOptions options,
        string publicKeyPath,
        string privateKeyPath,
        TextWriter output,
        TextWriter error)
    {
        var hasPublic = File.Exists(publicKeyPath);
        var hasPrivate = File.Exists(privateKeyPath);

        if (hasPublic && hasPrivate)
        {
            if (options.RegenerateKeys)
            {
                error.WriteLine("[!] License:RegenerateKeys=true is blocked because an existing key pair was found.");
                error.WriteLine("[!] Move the current keys manually if you intentionally want to replace them.");
                return LicenseGenerationExitCode.IncompleteKeyPair;
            }

            output.WriteLine($"[*] reusing existing key pair at {publicKeyPath}");
            return null;
        }

        if (hasPublic ^ hasPrivate)
        {
            error.WriteLine("[!] key pair is incomplete: exactly one key file exists.");
            error.WriteLine($"[!] public key exists: {hasPublic} ({publicKeyPath})");
            error.WriteLine($"[!] private key exists: {hasPrivate} ({privateKeyPath})");
            error.WriteLine("[!] refusing to overwrite the existing key file.");
            return LicenseGenerationExitCode.IncompleteKeyPair;
        }

        output.WriteLine($"[*] no key pair found, generating a new RSA-{RsaKeyPairGenerator.KeySizeBits} pair...");
        RsaKeyPairGenerator.GenerateAndSave(publicKeyPath, privateKeyPath);
        output.WriteLine($"[*] public key: {publicKeyPath}");
        output.WriteLine($"[*] private key: {privateKeyPath}");
        return null;
    }

    private static bool TryCopyPublicKeyToOutput(
        string publicKeyPath,
        string outputPath,
        TextWriter output,
        TextWriter error,
        out LicenseGenerationExitCode exitCode)
    {
        var outputDirectory = Path.GetDirectoryName(outputPath);
        if (string.IsNullOrEmpty(outputDirectory))
        {
            exitCode = LicenseGenerationExitCode.InvalidConfiguration;
            error.WriteLine("[!] output path does not include a directory.");
            return false;
        }

        var publicKeyDestination = Path.Combine(outputDirectory, Path.GetFileName(publicKeyPath));
        if (string.Equals(publicKeyPath, publicKeyDestination, StringComparison.OrdinalIgnoreCase))
        {
            exitCode = LicenseGenerationExitCode.Success;
            return true;
        }

        try
        {
            Directory.CreateDirectory(outputDirectory);
            var contents = File.ReadAllText(publicKeyPath);
            if (!TryWriteFileAtomically(publicKeyDestination, contents, error, out exitCode))
                return false;
            output.WriteLine($"[*] copied public key into output directory: {publicKeyDestination}");
            exitCode = LicenseGenerationExitCode.Success;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            error.WriteLine($"[!] failed to copy public key into output directory: {ex.Message}");
            exitCode = LicenseGenerationExitCode.FileSystemFailure;
            return false;
        }
    }

    private static bool TryWriteFileAtomically(
        string path,
        string contents,
        TextWriter error,
        out LicenseGenerationExitCode exitCode)
    {
        var fullPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath);
        if (string.IsNullOrEmpty(directory))
        {
            error.WriteLine($"[!] invalid file path: {path}");
            exitCode = LicenseGenerationExitCode.InvalidConfiguration;
            return false;
        }

        Directory.CreateDirectory(directory);

        var tempPath = Path.Combine(directory, $"{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
            {
                writer.Write(contents);
            }

            if (File.Exists(fullPath))
                File.Replace(tempPath, fullPath, null);
            else
                File.Move(tempPath, fullPath);

            exitCode = LicenseGenerationExitCode.Success;
            return true;
        }
        catch (LicenseEncryptionException)
        {
            throw;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            error.WriteLine($"[!] failed to write file '{fullPath}': {ex.Message}");
            exitCode = LicenseGenerationExitCode.FileSystemFailure;
            return false;
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }
}