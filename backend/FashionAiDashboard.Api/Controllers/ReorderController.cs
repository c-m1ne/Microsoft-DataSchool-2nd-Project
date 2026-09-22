using System.Security.Claims;
using FashionAiDashboard.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FashionAiDashboard.Api.Controllers;

public record RejectRequest(string Reason);

[ApiController]
[Route("api/reorder")]
[Authorize]
public class ReorderController : ControllerBase
{
    private readonly IReorderService _reorderService;
    private readonly ILogger<ReorderController> _logger;

    public ReorderController(IReorderService reorderService, ILogger<ReorderController> logger)
    {
        _reorderService = reorderService;
        _logger = logger;
    }

    // 현재 로그인한 사용자의 식별자(oid)를 추출한다. AuthController/ChatController와 동일한 패턴.
    private string GetCurrentUserId()
    {
        return User.FindFirstValue("oid")
            ?? User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? "unknown";
    }

    // GET /api/reorder
    // 승인이력 화면 목록. 프론트 기획서 7장 전환 우선순위 1위 대상.
    // 사용자 로그인(MSAL, 5장) 붙기 전까지는 인증 없이 열어둔다.
    [HttpGet]
    public async Task<ActionResult<object>> GetAll()
    {
        try
        {
            var items = await _reorderService.GetAllAsync();
            return Ok(items);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "발주추천 목록 조회 실패");
            return StatusCode(500, new { message = "발주추천 목록을 가져오지 못했습니다." });
        }
    }

    // GET /api/reorder/{id}
    [HttpGet("{id:int}")]
    public async Task<ActionResult<object>> GetById(int id)
    {
        try
        {
            var item = await _reorderService.GetByIdAsync(id);
            if (item is null) return NotFound(new { message = $"id={id} 발주추천 항목을 찾을 수 없습니다." });
            return Ok(item);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "발주추천 단건 조회 실패");
            return StatusCode(500, new { message = "발주추천 정보를 가져오지 못했습니다." });
        }
    }

    // POST /api/reorder/{id}/approve
    [HttpPost("{id:int}/approve")]
    public async Task<ActionResult<object>> Approve(int id)
    {
        try
        {
            var item = await _reorderService.ApproveAsync(id, decidedBy: GetCurrentUserId());
            if (item is null) return NotFound(new { message = $"id={id} 발주추천 항목을 찾을 수 없습니다." });
            return Ok(item);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "발주추천 승인 처리 실패");
            return StatusCode(500, new { message = "승인 처리에 실패했습니다." });
        }
    }

    // POST /api/reorder/{id}/reject
    [HttpPost("{id:int}/reject")]
    public async Task<ActionResult<object>> Reject(int id, [FromBody] RejectRequest request)
    {
        try
        {
            var item = await _reorderService.RejectAsync(id, request.Reason, decidedBy: GetCurrentUserId());
            if (item is null) return NotFound(new { message = $"id={id} 발주추천 항목을 찾을 수 없습니다." });
            return Ok(item);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "발주추천 반려 처리 실패");
            return StatusCode(500, new { message = "반려 처리에 실패했습니다." });
        }
    }

    // POST /api/reorder/recalculate
    // 배치가 자동화되기 전까지 수동으로 app.reorder_recommendation을 재계산.
    // 운영 전환 시 Azure Functions 타이머 트리거 등으로 대체 예정(기획서 4.4절 보류 항목과 별개).
    [HttpPost("recalculate")]
    public async Task<ActionResult<object>> Recalculate()
    {
        try
        {
            var count = await _reorderService.RecalculateAsync();
            return Ok(new { message = $"{count}건 재계산 완료" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "발주추천 재계산 실패");
            return StatusCode(500, new { message = "재계산에 실패했습니다." });
        }
    }
}
