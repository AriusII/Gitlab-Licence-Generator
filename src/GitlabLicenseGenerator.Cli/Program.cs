using GitlabLicenseGenerator.Core.Licensing.Configuration;

var builder = Host.CreateApplicationBuilder();
builder.Logging.ClearProviders();
builder.Services.Configure<LicenseGenerationOptions>(builder.Configuration.GetSection("License"));
builder.Services.AddHostedService<LicenseGenerationService>();

await builder.Build().RunAsync();