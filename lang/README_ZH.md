<div align="center">

# GitLab License Generator

<p align="center">
  <a href="../README.md">English</a> |
  <a href="README_FR.md">Français</a> |
  <a href="README_RU.md">Russian</a> |
  <a href="README_DE.md">Deutsch</a> |
  中文 |
  <a href="README_KO.md">한국어</a> |
  <a href="README_JA.md">日本語</a>
</p>

</div>

## 项目用途

本项目用于生成**兼容 GitLab EE Ultimate 19.6.4 的离线许可证**，面向本地开发与测试环境。

默认发布配置包含：

- Ultimate 计划
- 最大用户数
- 很远的过期时间
- 启用所有受支持的 add-on
- 启用离线云许可相关字段

## 如何使用

### Docker Compose（推荐）

```bash
docker compose up --build
```

输出文件：

- `output/result.gitlab-license`
- `output/public.key`
- 可选 `output/license.json`

### 源码运行（.NET 11）

```bash
dotnet run --project src/GitlabLicenseGenerator.Cli
```

### GitHub Actions

在 **Actions > CI/CD > Run workflow** 中可直接生成许可证，无需本地安装 .NET 或 Docker。

## 自定义配置

主要配置位于：

- `src/GitlabLicenseGenerator.Cli/appsettings.json` 的 `License` 节点

常用项：

- `Plan`
- `UserCount`
- `ExpireYear`
- `IncludeAddOns`
- `RegenerateKeys`
- `PlainLicensePath`

也可通过环境变量覆盖：`License__...`

## CI/CD 与 Docker

- CI 覆盖 restore、build、analyzer/format、漏洞审计、测试、OpenSSL 互通与 Docker build。
- `workflow_dispatch` 支持参数化生成。
- 私钥不会作为 artifact 上传。
- Docker 方案已按 `keys/` 与 `output/` 卷挂载方式准备好。

## 安装到 GitLab

1. 将公钥复制到  
   `/opt/gitlab/embedded/service/gitlab-rails/.license_encryption_key.pub`
2. 执行 `gitlab-ctl reconfigure` 与 `gitlab-ctl restart`
3. 在 **Admin Area > Settings > General > Add License** 上传许可证

