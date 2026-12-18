FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

# Copy build infrastructure and project files first so `dotnet restore` is cached
# independently of application source changes.
COPY Directory.Build.props Directory.Packages.props GitlabLicenseGenerator.slnx NuGet.Config ./
COPY src/GitlabLicenseGenerator.Cli/GitlabLicenseGenerator.Cli.csproj src/GitlabLicenseGenerator.Cli/
COPY src/GitlabLicenseGenerator.Core/GitlabLicenseGenerator.Core.csproj src/GitlabLicenseGenerator.Core/
RUN dotnet restore src/GitlabLicenseGenerator.Cli/GitlabLicenseGenerator.Cli.csproj

COPY src/ src/
RUN dotnet publish src/GitlabLicenseGenerator.Cli/GitlabLicenseGenerator.Cli.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/runtime:11.0
WORKDIR /license-generator

COPY --from=build /app ./

# Private and public key files are intentionally not copied into the image. The container generates
# a private key under /license-generator/keys on first run and the mount below persists it outside
# the image. Only the public key is copied into /license-generator/output for GitLab.
RUN mkdir -p /license-generator/output
VOLUME ["/license-generator/keys", "/license-generator/output"]

# Runs as root deliberately: when ./keys or ./output is bind-mounted from the host (the documented
# way to persist them), Docker creates that host directory as root:root before the container starts,
# which a non-root container user could never write into no matter how the image itself was chowned.
# This tool makes no network calls and runs once, so the usual non-root hardening isn't worth breaking
# the "mount ./output to persist it" flow the README documents.
ENTRYPOINT ["dotnet", "glgen.dll"]
