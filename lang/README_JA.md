<div align="center">

# GitLab License Generator

<p align="center">
  <a href="../README.md">English</a> |
  <a href="README_FR.md">Français</a> |
  <a href="README_RU.md">Russian</a> |
  <a href="README_DE.md">Deutsch</a> |
  <a href="README_ZH.md">中文</a> |
  <a href="README_KO.md">한국어</a> |
  日本語
</p>

</div>

## プロジェクト概要

このプロジェクトは、ローカル開発/検証向けに **GitLab EE Ultimate 19.6.4 互換のオフラインライセンス** を生成します。

デフォルト公開プロファイル:

- Ultimate プラン
- 最大ユーザー数
- 長期有効期限
- 対応 add-on をすべて有効化
- オフラインクラウドライセンス関連フラグを有効化

## 使い方

### Docker Compose（推奨）

```bash
docker compose up --build
```

出力:

- `output/result.gitlab-license`
- `output/public.key`
- 任意で `output/license.json`

### ソース実行（.NET 11）

```bash
dotnet run --project src/GitlabLicenseGenerator.Cli
```

### GitHub Actions

**Actions > CI/CD > Run workflow** から、ローカル環境なしでライセンス生成が可能です。

## カスタマイズ

主な設定は以下です:

- `src/GitlabLicenseGenerator.Cli/appsettings.json` の `License` セクション

代表項目:

- `Plan`
- `UserCount`
- `ExpireYear`
- `IncludeAddOns`
- `RegenerateKeys`
- `PlainLicensePath`

環境変数（`License__...`）でも上書きできます。

## CI/CD と Docker

- CI は restore/build/analyzer・format/脆弱性監査/テスト/OpenSSL 互換チェック/Docker build を実行します。
- `workflow_dispatch` でパラメータ付き手動実行が可能です。
- 秘密鍵は artifact にアップロードされません。
- Docker は `keys/` と `output/` マウント前提でそのまま利用できます。

## GitLab への適用

1. 公開鍵を  
   `/opt/gitlab/embedded/service/gitlab-rails/.license_encryption_key.pub` に配置
2. `gitlab-ctl reconfigure` と `gitlab-ctl restart` を実行
3. **Admin Area > Settings > General > Add License** でライセンスをアップロード

