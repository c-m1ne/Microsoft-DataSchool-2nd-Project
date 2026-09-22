namespace FashionAiDashboard.Client.Services;

// Solar-Client 앱 등록 값들. ClientId/TenantId는 비밀값이 아니라 코드에 그대로 둬도 안전하다
// (실제 보안 경계는 백엔드의 토큰 검증 + Entra 앱 역할 배정이 담당함).
public static class AuthConfig
{
    public const string ClientId = "33d72c20-8f99-419a-9fb6-b213c87ea85d";
    public const string TenantId = "5fb256f0-fbf2-40d2-81d5-bac1b32c419d";

    // "API 표시"에서 추가한 범위. api://{ClientId}/access_as_user 형태여야 한다.
    public static readonly string[] Scopes = { $"api://{ClientId}/access_as_user" };

    // Azure App Service에 배포된 백엔드 주소 (Solar-backend-api, Korea Central).
    // 로컬에서 백엔드를 직접 띄워 테스트하고 싶으면 아래 줄을 http://localhost:5110 으로 바꿔서 쓰면 된다.
    public const string ApiBaseUrl = "https://solar-backend-api-fagkdne3abcceffg.koreacentral-01.azurewebsites.net";
}
