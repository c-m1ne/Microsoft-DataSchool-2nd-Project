namespace FashionAiDashboard.Client.Services;

// Solar-Client 앱 등록 값들. ClientId/TenantId는 비밀값이 아니라 코드에 그대로 둬도 안전하다
// (실제 보안 경계는 백엔드의 토큰 검증 + Entra 앱 역할 배정이 담당함).
public static class AuthConfig
{
    public const string ClientId = "33d72c20-8f99-419a-9fb6-b213c87ea85d";
    public const string TenantId = "5fb256f0-fbf2-40d2-81d5-bac1b32c419d";

    // "API 표시"에서 추가한 범위. api://{ClientId}/access_as_user 형태여야 한다.
    public static readonly string[] Scopes = { $"api://{ClientId}/access_as_user" };

    // 로컬 개발 중인 백엔드 주소. MacCatalyst 앱은 Mac 자체에서 실행되므로
    // dotnet run으로 띄운 로컬 서버를 localhost로 바로 호출할 수 있다.
    // 배포 단계에서는 실제 Azure App Service 주소로 바꿔야 한다.
    public const string ApiBaseUrl = "http://localhost:5110";
}
