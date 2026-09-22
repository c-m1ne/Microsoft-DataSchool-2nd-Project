using System.Security.Claims;
using FashionAiDashboard.Api.Models.Chat;
using FashionAiDashboard.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FashionAiDashboard.Api.Controllers;

// 로그인한 사용자가 보낸 메시지를 실제로 저장/조회하는 API.
// 상대방(recipientKey)은 아직 실제 로그인 계정이 아니라 프론트 목업 직원 목록의 Id를 그대로 쓴다
// (ChatService/ChatMessageRecord 주석 참고) — 로스터 기능이 붙기 전까지의 1단계 범위.
[ApiController]
[Route("api/chat")]
[Authorize]
public class ChatController : ControllerBase
{
    private readonly IChatService _chatService;
    private readonly ILogger<ChatController> _logger;

    public ChatController(IChatService chatService, ILogger<ChatController> logger)
    {
        _chatService = chatService;
        _logger = logger;
    }

    private (string Id, string Name) GetCurrentUser()
    {
        var objectId = User.FindFirstValue("oid") ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        var displayName = User.FindFirstValue("name") ?? User.Identity?.Name ?? "";
        return (objectId, displayName);
    }

    // GET /api/chat/{recipientKey}
    [HttpGet("{recipientKey}")]
    public async Task<ActionResult<object>> GetThread(string recipientKey)
    {
        try
        {
            var (myId, _) = GetCurrentUser();
            if (string.IsNullOrEmpty(myId)) return Unauthorized();

            var messages = await _chatService.GetThreadAsync(myId, recipientKey);
            return Ok(messages);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "채팅 스레드 조회 실패");
            return StatusCode(500, new { message = "채팅 내역을 가져오지 못했습니다." });
        }
    }

    // POST /api/chat/{recipientKey}
    [HttpPost("{recipientKey}")]
    public async Task<ActionResult<object>> Send(string recipientKey, [FromBody] SendChatMessageRequest request)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.Text)) return BadRequest(new { message = "메시지 내용이 비어있습니다." });

            var (myId, myName) = GetCurrentUser();
            if (string.IsNullOrEmpty(myId)) return Unauthorized();

            var message = await _chatService.SendAsync(myId, myName, recipientKey, request.Text.Trim());
            return Ok(message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "채팅 메시지 전송 실패");
            return StatusCode(500, new { message = "메시지 전송에 실패했습니다." });
        }
    }
}
