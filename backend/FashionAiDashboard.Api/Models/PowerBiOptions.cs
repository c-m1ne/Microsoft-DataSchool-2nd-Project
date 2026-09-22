namespace FashionAiDashboard.Api.Models;

// appsettings.json의 "PowerBi" 섹션과 매핑되는 옵션 클래스.
// ClientSecret은 appsettings.json에 평문으로 넣지 않는다 — 로컬 개발은
// `dotnet user-secrets set "PowerBi:ClientSecret" "..."` 로, 배포 환경은
// Key Vault 참조로 주입한다(9장 배포 아키텍처 참고).
public class PowerBiOptions
{
    public const string SectionName = "PowerBi";

    public string TenantId { get; set; } = "";
    public string ClientId { get; set; } = "";
    public string ClientSecret { get; set; } = "";
    public string WorkspaceId { get; set; } = "";
    public string ReportId { get; set; } = "";
}
