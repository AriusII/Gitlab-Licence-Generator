namespace GitlabLicenseGenerator.Core.Crypto.Serialization;

public static partial class LicenseBoundary
{
    [GeneratedRegex(@"(\A|\r?\n)-*BEGIN .+? LICENSE-*\r?\n")]
    private static partial Regex BoundaryStartRegex();

    [GeneratedRegex(@"\r?\n-*END .+? LICENSE-*(\r?\n|\z)")]
    private static partial Regex BoundaryEndRegex();

    public static string AddBoundary(string data, string productName)
    {
        data = RemoveBoundary(data);
        var upperName = productName.ToUpperInvariant();

        return string.Join('\n',
            Pad($"BEGIN {upperName} LICENSE", 60),
            data.Trim(),
            Pad($"END {upperName} LICENSE", 60));
    }

    public static string RemoveBoundary(string data)
    {
        var afterStart = BoundaryStartRegex().Split(data);
        var afterBoundary = afterStart[^1];
        var beforeEnd = BoundaryEndRegex().Split(afterBoundary);
        return beforeEnd[0];
    }

    private static string Pad(string message, int width)
    {
        var totalPadding = Math.Max(width - message.Length, 0);
        var half = totalPadding / 2.0;
        return new string('-', (int)Math.Ceiling(half)) + message + new string('-', (int)Math.Floor(half));
    }
}