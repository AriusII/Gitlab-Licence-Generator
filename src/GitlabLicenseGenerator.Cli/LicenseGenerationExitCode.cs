namespace GitlabLicenseGenerator.Cli;

internal enum LicenseGenerationExitCode
{
    Success = 0,
    InvalidConfiguration = 2,
    IncompleteKeyPair = 3,
    KeyLoadFailed = 4,
    ValidationFailed = 5,
    FileSystemFailure = 6,
    CryptoFailure = 7,
    UnexpectedFailure = 10
}
