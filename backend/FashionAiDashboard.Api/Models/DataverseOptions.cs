namespace FashionAiDashboard.Api.Models;

// appsettings.json의 "Dataverse" 섹션과 매핑되는 옵션 클래스.
// ClientSecret은 appsettings.json에 평문으로 넣지 않는다 — 로컬 개발은
// `dotnet user-secrets set "Dataverse:ClientSecret" "..."` 로, 배포 환경은
// Key Vault 참조로 주입한다(PowerBiOptions와 동일한 방식).
public class DataverseOptions
{
    public const string SectionName = "Dataverse";

    public string TenantId { get; set; } = "";
    public string ClientId { get; set; } = "";
    public string ClientSecret { get; set; } = "";

    // Dataverse 환경 URL. 예: https://org865f8e8f.crm21.dynamics.com
    public string EnvironmentUrl { get; set; } = "";
}
