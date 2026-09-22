# Azure App Service 배포 체크리스트

이 문서는 `backend/FashionAiDashboard.Api`를 Azure App Service에 처음 배포할 때 필요한
준비 항목을 정리한 것. 코드 쪽 준비(Key Vault 연동, `/health`, Application Insights,
ForwardedHeaders)는 이미 되어 있음 — 여기 적힌 나머지는 Azure 구독 안에서
실제 리소스를 만드는 작업이라 사람이 직접 진행해야 함.

## 1. 만들어야 할 Azure 리소스

- **App Service Plan + App Service** (Linux, .NET 10 runtime)
- **Azure SQL Database** — 이미 있는 Azure SQL을 그대로 쓸지, 배포용으로 별도 DB를 둘지 결정 필요
- **Key Vault** — 연결 문자열/EntraId/PowerBI 시크릿 보관용
- **Application Insights** (선택이지만 강력 추천 — 배포 후 수정이 잦을 예정이라 모니터링 미리 있는 게 좋음)

## 2. App Service Configuration에 설정할 값

App Service → Configuration → Application settings에 아래 키들을 추가:

| 키 | 값 |
|---|---|
| `KeyVaultName` | 만든 Key Vault 이름 (URI 아님, 이름만) |
| `EntraId__Instance` | `https://login.microsoftonline.com/` |
| `EntraId__TenantId` | 테넌트 ID |
| `EntraId__ClientId` | 백엔드 API용으로 등록된 앱의 Client ID |
| `APPLICATIONINSIGHTS_CONNECTION_STRING` | Application Insights 리소스의 연결 문자열 |

`ConnectionStrings__FashionAiDb`, `PowerBi__ClientSecret` 등 진짜 시크릿 값은
App Service Configuration에 직접 넣기보다 **Key Vault에 등록**하고 `KeyVaultName`만
설정하는 쪽을 권장 (코드가 이미 그렇게 동작하도록 되어 있음 — `Program.cs` 참고).

## 3. 권한 설정

App Service의 **System-assigned Managed Identity**를 켜고, 그 Identity에
Key Vault의 **Key Vault Secrets User** 역할을 부여해야 `DefaultAzureCredential`이
Key Vault를 읽을 수 있음.

## 4. Entra ID(앱 등록) 쪽 확인

- 백엔드 API 앱 등록의 **Expose an API** 설정이 프론트(MAUI 클라이언트) 앱 등록에서
  요청하는 scope와 일치하는지 확인
- 배포된 App Service의 실제 URL이 확정되면, 필요 시 앱 등록의 Redirect URI/Identifier URI 갱신

## 5. 배포 방식

- 최초엔 `dotnet publish` 결과물을 `az webapp deploy`로 수동 배포해도 되지만,
  "배포 이후 수정이 잦을 예정"이라는 점을 감안하면 **GitHub Actions CI/CD**를
  일찍 세팅하는 게 이득 (push 한 번으로 재배포, 수동 zip 배포 반복 안 해도 됨).
- Azure 쪽은 **OIDC 기반 federated credential**을 권장 (Service Principal 시크릿을
  GitHub Secrets에 오래 저장해두는 것보다 안전).

## 6. 배포 후 확인

- `https://<app-name>.azurewebsites.net/health` → `Healthy` 응답 확인
- MAUI 클라이언트의 `AuthConfig.ApiBaseUrl`을 로컬(`http://localhost:5110`)에서
  배포된 URL로 변경
- 승인이력(발주추천 승인/반려), 협업허브 채팅 등 인증이 걸린 기능이 배포 환경에서도
  정상 동작하는지 재확인

## 7. Dataverse/RAG와의 관계

Dataverse 연동과 RAG는 이 배포와 독립적인 별도 기능 — 지금 배포되는 범위(승인이력,
협업허브, 홈, 예측대조, 데이터 조회)에는 영향 없음. Dataverse 데이터가 준비되면
그 기능만 별도로 개발해서 같은 App Service에 재배포하면 됨 (App Service를 새로 만들
필요 없음).
