using FashionAiDashboard.Api.Models.Lookup;
using FashionAiDashboard.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FashionAiDashboard.Api.Controllers;

// 데이터조회 탭 설계서(나경, 2026-09-25) 7절. 칩 조회(/questions, /run)는 그대로 두고,
// 정책 질문(/ask)은 나경 결정(2026-09-24, Foundry gpt-5.6-terra + 프롬프트 내장 방식)에
// 따라 여기서 연결한다.
[ApiController]
[Route("api/lookup")]
[Authorize]
public class LookupController : ControllerBase
{
    private readonly ILookupService _lookupService;
    private readonly IPolicyChatService _policyChatService;
    private readonly ILogger<LookupController> _logger;

    public LookupController(ILookupService lookupService, IPolicyChatService policyChatService, ILogger<LookupController> logger)
    {
        _lookupService = lookupService;
        _policyChatService = policyChatService;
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

    // POST /api/lookup/ask — 정책 질문(우측 채팅). Foundry 배포 모델(gpt-5.6-terra) 호출.
    [HttpPost("ask")]
    public async Task<ActionResult<PolicyAskResponseDto>> Ask([FromBody] PolicyAskRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.Question))
        {
            return BadRequest(new { message = "질문을 입력해 주세요." });
        }

        try
        {
            var result = await _policyChatService.AskAsync(request.Question, request.History);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "정책 챗봇 설정 누락");
            return StatusCode(503, new { message = "정책 챗봇이 아직 설정되지 않았어요 — 관리자에게 문의해 주세요." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "정책 챗봇 질의 실패 (question={Question})", request.Question);
            return StatusCode(500, new { message = "답변을 가져오지 못했어요 — 다시 시도해 주세요." });
        }
    }
}
