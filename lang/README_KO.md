<div align="center">

# GitLab License Generator

<p align="center">
  <a href="../README.md">English</a> |
  <a href="README_FR.md">Français</a> |
  <a href="README_RU.md">Russian</a> |
  <a href="README_DE.md">Deutsch</a> |
  <a href="README_ZH.md">中文</a> |
  한국어 |
  <a href="README_JA.md">日本語</a>
</p>

</div>

## 프로젝트 목적

이 프로젝트는 로컬 개발/테스트 환경을 위해 **GitLab EE Ultimate 19.6.4 호환 오프라인 라이선스**를 생성합니다.

기본 발행 프로필:

- Ultimate 플랜
- 최대 사용자 수
- 장기 만료일
- 지원되는 add-on 전체 활성화
- 오프라인 클라우드 라이선스 관련 필드 활성화

## 사용 방법

### Docker Compose (권장)

```bash
docker compose up --build
```

생성 결과:

- `output/result.gitlab-license`
- `output/public.key`
- 선택적 `output/license.json`

### 소스 실행 (.NET 11)

```bash
dotnet run --project src/GitlabLicenseGenerator.Cli
```

### GitHub Actions

**Actions > CI/CD > Run workflow** 에서 로컬 설치 없이 라이선스를 생성할 수 있습니다.

## 커스터마이징

주요 설정 위치:

- `src/GitlabLicenseGenerator.Cli/appsettings.json` 의 `License` 섹션

주요 항목:

- `Plan`
- `UserCount`
- `ExpireYear`
- `IncludeAddOns`
- `RegenerateKeys`
- `PlainLicensePath`

환경 변수(`License__...`)로도 오버라이드할 수 있습니다.

## CI/CD 및 Docker

- CI는 restore/build/analyzer/format/취약점 감사/테스트/OpenSSL 상호운용성/Docker build를 수행합니다.
- `workflow_dispatch`로 수동 파라미터 기반 생성이 가능합니다.
- 개인키는 artifact로 업로드되지 않습니다.
- Docker 구성은 `keys/`, `output/` 볼륨 기반으로 즉시 사용 가능하게 준비되어 있습니다.

## GitLab 적용

1. 공개키를  
   `/opt/gitlab/embedded/service/gitlab-rails/.license_encryption_key.pub` 로 복사
2. `gitlab-ctl reconfigure` 및 `gitlab-ctl restart` 실행
3. **Admin Area > Settings > General > Add License**에서 라이선스 업로드

