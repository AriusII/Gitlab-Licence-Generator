namespace GitlabLicenseGenerator.Core.Crypto.Abstractions;

public interface ILicenseEncryptor
{
    string Encrypt(string plaintextJson, RSA privateKey);

    string Decrypt(string licenseFileContents, RSA publicKey);

    string Reencrypt(string licenseFileContents, string newPlaintextJson, RSA publicKey);
}