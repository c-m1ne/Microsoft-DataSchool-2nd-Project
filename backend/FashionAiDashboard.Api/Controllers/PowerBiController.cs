using FashionAiDashboard.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FashionAiDashboard.Api.Controllers;

[ApiController]
[Route("api/powerbi")]
[Authorize]
public class PowerBiController : ControllerBase
{
    private readonly IPowerBiEmbedService _embedService;
    private readonly ILogger<PowerBiController> _logger;

    public PowerBiController(IPowerBiEmbedService embedService, ILogger<PowerBiController> logger)
    {
        _embedService = embedService;
        _logger = logger;
    }

    // GET /api/powerbi/embed-info
    // 홈 화면 WebView가 이 엔드포인트를 호출해서 Power BI 리포트를 로드한다.
    // MSAL 로그인이 붙은 뒤로 [Authorize] 적용 — 프론트에서 이 엔드포인트를 호출할 때도
    // ChatApiService/ReorderApiService와 동일하게 Bearer 토큰을 실어 보내야 한다
    // (아직 프론트 쪽에서 이 엔드포인트를 호출하는 코드가 없어서 지금 붙여도 기존 기능에 영향 없음).
    [HttpGet("embed-info")]
    public async Task<ActionResult<object>> GetEmbedInfo()
    {
        try
        {
            var info = await _embedService.GetHomeReportEmbedInfoAsync();
            return Ok(new
            {
                embedUrl = info.EmbedUrl,
                embedToken = info.EmbedToken,
                reportId = info.ReportId,
                tokenExpiresAt = info.TokenExpiresAt
            });
        }
        catch (InvalidOperationException ex)
        {
            // 설정값(WorkspaceId/ReportId/ClientSecret)이 아직 안 채워진 경우
            _logger.LogWarning(ex, "Power BI 설정이 아직 완료되지 않음");
            return StatusCode(503, new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Power BI 임베드 토큰 발급 실패");
            return StatusCode(500, new { message = "임베드 정보를 가져오지 못했습니다." });
        }
    }
}
