using Azure.Identity;
using FashionAiDashboard.Api.Models;
using Microsoft.Extensions.Options;
using Microsoft.PowerBI.Api;
using Microsoft.PowerBI.Api.Models;

namespace FashionAiDashboard.Api.Services;

// Power BI Embedded 임베드 토큰 발급 서비스.
// 서비스 주체(클라이언트 자격 증명 흐름)로 Entra ID에 인증한 뒤, 홈 화면용
// 리포트의 임베드 URL과 임베드 토큰을 발급해서 MAUI WebView에 그대로 전달한다.
//
// 2026-09-16 2차 수정: 실제 `dotnet build` 에러를 보고 Microsoft.PowerBI.Api 5.1.0의
// 실제 시그니처에 맞춰 다시 고쳤다.
//   - PowerBIClient는 IDisposable이 아니라서 using 선언 제거.
//   - Reports.GetReportInGroupAsync / GenerateTokenInGroupAsync는 Azure.Core의
//     Response<T>로 감싸서 반환하므로 .Value로 실제 객체를 꺼내야 한다.
//   - GenerateTokenRequest의 AccessLevel은 string이 아니라 TokenAccessLevel
//     열거형이라, 문자열 생성자 대신 객체 초기화 구문으로 설정한다.
public class PowerBiEmbedService : IPowerBiEmbedService
{
    private readonly PowerBiOptions _options;

    public PowerBiEmbedService(IOptions<PowerBiOptions> options)
    {
        _options = options.Value;
    }

    public async Task<PowerBiEmbedInfo> GetHomeReportEmbedInfoAsync()
    {
        if (string.IsNullOrWhiteSpace(_options.WorkspaceId) || string.IsNullOrWhiteSpace(_options.ReportId))
        {
            throw new InvalidOperationException(
                "PowerBi:WorkspaceId / PowerBi:ReportId가 설정되지 않았다. " +
                "작업 영역 이전과 리포트 확인이 끝난 뒤 appsettings에 채워 넣어야 한다.");
        }

        if (string.IsNullOrWhiteSpace(_options.ClientSecret))
        {
            throw new InvalidOperationException(
                "PowerBi:ClientSecret이 설정되지 않았다. User Secrets(로컬) 또는 " +
                "Key Vault 참조(배포 환경)로 주입해야 한다 — appsettings.json에 평문으로 넣지 말 것.");
        }

        var credential = new ClientSecretCredential(_options.TenantId, _options.ClientId, _options.ClientSecret);
        var client = new PowerBIClient(credential);

        var workspaceId = Guid.Parse(_options.WorkspaceId);
        var reportId = Guid.Parse(_options.ReportId);

        var reportResponse = await client.Reports.GetReportInGroupAsync(workspaceId, reportId);
        var report = reportResponse.Value;

        var generateTokenRequest = new GenerateTokenRequest
        {
            AccessLevel = TokenAccessLevel.View
        };

        var embedTokenResponse = await client.Reports.GenerateTokenInGroupAsync(
            workspaceId, reportId, generateTokenRequest);
        var embedTokenResult = embedTokenResponse.Value;

        return new PowerBiEmbedInfo
        {
            EmbedUrl = report.EmbedUrl,
            EmbedToken = embedTokenResult.Token,
            ReportId = report.Id.ToString(),
            TokenExpiresAt = embedTokenResult.Expiration.UtcDateTime
        };
    }
}
