using System.Linq;
using FashionAiDashboard.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FashionAiDashboard.Api.Controllers;

// Dataverse(ReorderRecommendation 테이블) 조회를 내부 대시보드에 노출하는 컨트롤러.
// PowerBiController와 동일한 컨벤션: [Authorize] 필수(과거 이 어노테이션 누락으로 인증 없이
// 접근 가능했던 버그가 있었기 때문에 새 컨트롤러를 만들 때마다 반드시 확인해야 한다).
[ApiController]
[Route("api/dataverse")]
[Authorize]
public class DataverseController : ControllerBase
{
    private readonly IDataverseService _dataverseService;
    private readonly ILogger<DataverseController> _logger;

    public DataverseController(IDataverseService dataverseService, ILogger<DataverseController> logger)
    {
        _dataverseService = dataverseService;
        _logger = logger;
    }

    // GET api/dataverse/reorder-recommendations
    // 현재는 스키마 확정 전이라 원시 OData JSON을 그대로 반환한다.
    [HttpGet("reorder-recommendations")]
    public async Task<ActionResult<object>> GetReorderRecommendations()
    {
        try
        {
            var items = await _dataverseService.GetReorderRecommendationsAsync();
            var response = items.Select(FashionAiDashboard.Api.Models.ReorderRecommendationResponse.FromDto).ToList();
            return Ok(response);
        }
        catch (InvalidOperationException ex)
        {
            // 설정(시크릿/환경 URL 등)이 아직 안 끝난 상태 -> 503으로 구분해서 응답.
            _logger.LogWarning(ex, "Dataverse 설정이 아직 완료되지 않음");
            return StatusCode(503, new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ReorderRecommendation 조회 실패");
            return StatusCode(500, new { message = "재발주 추천 데이터를 가져오지 못했습니다." });
        }
    }

    // GET api/dataverse/collabhub-posts
    // 협업허브 게시판용 — Power Automate가 ReorderRecommendation 승인/반려 처리 뒤에
    // CollabHubPost 테이블에 남긴 알림 로그를 그대로 읽어온다(앱은 읽기 전용).
    [HttpGet("collabhub-posts")]
    public async Task<ActionResult<object>> GetCollabHubPosts()
    {
        try
        {
            var items = await _dataverseService.GetCollabHubPostsAsync();
            var response = items.Select(FashionAiDashboard.Api.Models.CollabHubPostResponse.FromDto).ToList();
            return Ok(response);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Dataverse 설정이 아직 완료되지 않음");
            return StatusCode(503, new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "CollabHubPost 조회 실패");
            return StatusCode(500, new { message = "협업허브 게시글을 가져오지 못했습니다." });
        }
    }
}
