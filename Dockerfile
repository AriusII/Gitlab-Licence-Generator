FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props GitlabLicenseGenerator.slnx NuGet.Config ./
COPY src/GitlabLicenseGenerator.Cli/GitlabLicenseGenerator.Cli.csproj src/GitlabLicenseGenerator.Cli/
COPY src/GitlabLicenseGenerator.Core/GitlabLicenseGenerator.Core.csproj src/GitlabLicenseGenerator.Core/
RUN dotnet restore src/GitlabLicenseGenerator.Cli/GitlabLicenseGenerator.Cli.csproj

COPY src/ src/
RUN dotnet publish src/GitlabLicenseGenerator.Cli/GitlabLicenseGenerator.Cli.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/runtime:11.0
WORKDIR /license-generator

COPY --from=build /app ./

ENV License__Plan=ultimate \
    License__UserCount=2147483647 \
    License__ExpireYear=2500

RUN mkdir -p /license-generator/output
VOLUME ["/license-generator/keys", "/license-generator/output"]

ENTRYPOINT ["dotnet", "glgen.dll"]
