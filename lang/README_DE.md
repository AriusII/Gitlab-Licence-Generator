<div align="center">

# GitLab License Generator

<p align="center">
  <a href="../README.md">English</a> |
  <a href="README_FR.md">Français</a> |
  <a href="README_RU.md">Russian</a> |
  Deutsch |
  <a href="README_ZH.md">中文</a> |
  <a href="README_KO.md">한국어</a> |
  <a href="README_JA.md">日本語</a>
</p>

</div>

## Zweck

Dieses Projekt erzeugt eine **offline-kompatible GitLab EE Ultimate-Lizenz (Zielprofil 19.6.4)** für lokale Entwicklungs- und Testumgebungen.

Standardprofil:

- Ultimate-Plan
- maximale Benutzerzahl
- weit entfernte Ablaufzeit
- alle unterstützten Add-ons aktiviert
- kompatible Offline-Cloud-Lizenzfelder gesetzt

## Nutzung

### Docker Compose (empfohlen)

```bash
docker compose up --build
```

Ausgabe:

- `output/result.gitlab-license`
- `output/public.key`
- optional `output/license.json`

### Aus Quellcode (.NET 11)

```bash
dotnet run --project src/GitlabLicenseGenerator.Cli
```

### GitHub Actions

Über **Actions > CI/CD > Run workflow** kann die Lizenz ohne lokale Installation erzeugt werden.

## Anpassung

Alle Optionen liegen unter `License` in:

- `src/GitlabLicenseGenerator.Cli/appsettings.json`

Wichtige Felder:

- `Plan`
- `UserCount`
- `ExpireYear`
- `IncludeAddOns`
- `RegenerateKeys`
- `PlainLicensePath`

Zusätzlich sind dieselben Werte per Umgebungsvariablen möglich (`License__...`).

## CI/CD und Docker

- CI validiert Restore, Build, Analyzer/Format, Security-Audit, Tests, OpenSSL-Interop und Docker-Build.
- Workflow-Dispatch bietet sichere Parameter für manuelle Generierung.
- Private Schlüssel werden nicht als Artifact veröffentlicht.
- Docker-Setup ist auf sofortige Nutzung mit `keys/` und `output/` vorbereitet.

## Lizenz installieren

1. Öffentlichen Schlüssel nach  
   `/opt/gitlab/embedded/service/gitlab-rails/.license_encryption_key.pub` kopieren.
2. `gitlab-ctl reconfigure` und `gitlab-ctl restart`.
3. Lizenz in **Admin Area > Settings > General > Add License** hochladen.

