using FashionAiDashboard.Api.Models.Lookup;
using FashionAiDashboard.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FashionAiDashboard.Api.Controllers;

// 데이터조회 탭 설계서(나경, 2026-09-25) 7절. /ask(자연어·정책)는 LLM 연동 전이라
// 이번 단계에서는 뺐다 — 칩 조회(/questions, /run)만 우선 연결한다.
[ApiController]
[Route("api/lookup")]
[Authorize]
public class LookupController : ControllerBase
{
    private readonly ILookupService _lookupService;
    private readonly ILogger<LookupController> _logger;

    public LookupController(ILookupService lookupService, ILogger<LookupController> logger)
    {
        _lookupService = lookupService;
        _logger = logger;
    }

    // GET /api/lookup/questions
    [HttpGet("questions")]
    public ActionResult<List<LookupQuestionDto>> GetQuestions()
    {
        return Ok(_lookupService.GetQuestions());
    }

    // POST /api/lookup/run
    [HttpPost("run")]
    public async Task<ActionResult<LookupResponseDto>> Run([FromBody] LookupRunRequestDto request)
    {
        try
        {
            var result = await _lookupService.RunAsync(request.QuestionId, request.Period);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "데이터조회 칩 실행 실패 (questionId={QuestionId})", request.QuestionId);
            return StatusCode(500, new { message = "조회하지 못했어요 — 다시 시도해 주세요." });
        }
    }
}
