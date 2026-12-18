using GitlabLicenseGenerator.Core.Licensing.Configuration;

namespace GitlabLicenseGenerator.Cli;

internal sealed class LicenseGenerationService(
    IOptions<LicenseGenerationOptions> options,
    IHostApplicationLifetime lifetime) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        var exitCode = LicenseGenerationOrchestrator.Generate(options.Value, Console.Out, Console.Error);
        Environment.ExitCode = (int)exitCode;
        lifetime.StopApplication();
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}