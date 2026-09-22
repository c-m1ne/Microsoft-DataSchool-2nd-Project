using System.Security.Claims;
using FashionAiDashboard.Api.Models.Auth;
using FashionAiDashboard.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FashionAiDashboard.Api.Controllers;

[ApiController]
[Route("api/auth")]
[Authorize]
public class AuthController : ControllerBase
{
    // 프론트 UserRole enum(Models/AuthModels.cs)과 철자를 정확히 맞춰야 한다 —
    // Entra ID 앱 역할의 "값(value)"도 이 5개와 동일하게 등록해야 함.
    private static readonly string[] KnownRoles = { "Md", "Designer", "Marketer", "Scm", "Executive" };

    private readonly ILogger<AuthController> _logger;
    private readonly IUserDirectoryService _userDirectory;

    public AuthController(ILogger<AuthController> logger, IUserDirectoryService userDirectory)
    {
        _logger = logger;
        _userDirectory = userDirectory;
    }

    // GET /api/auth/me
    // MAUI 쪽이 MSAL로 발급받은 액세스 토큰을 Authorization: Bearer 헤더로 실어 보내면,
    // 미들웨어(Program.cs의 AddMicrosoftIdentityWebApi)가 먼저 토큰을 검증하고,
    // 여기서는 검증된 클레임만 꺼내서 프로필 형태로 내려준다.
    [HttpGet("me")]
    public async Task<ActionResult<UserProfileDto>> GetMe()
    {
        var objectId = User.FindFirstValue("oid") ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        var displayName = User.FindFirstValue("name") ?? User.Identity?.Name ?? "";
        var email = User.FindFirstValue("preferred_username") ?? User.FindFirstValue(ClaimTypes.Email) ?? "";

        var rawRoles = User.FindAll(ClaimTypes.Role)
            .Concat(User.FindAll("roles"))
            .Select(c => c.Value)
            .Distinct()
            .ToList();

        var matchedRole = rawRoles.FirstOrDefault(r => KnownRoles.Contains(r));

        if (matchedRole is null)
        {
            _logger.LogWarning(
                "objectId={ObjectId}에 알려진 앱 역할이 배정되지 않음 (원본 roles={RawRoles})",
                objectId, string.Join(",", rawRoles));
        }
        else
        {
            // 역할까지 확인된 계정만 "등록된 사람" 명부에 올린다 — 일정 추가 폼 등의
            // 사람 선택 드롭다운이 여기서 자동으로 채워진다.
            await _userDirectory.UpsertAsync(objectId, displayName, email, matchedRole);
        }

        return Ok(new UserProfileDto
        {
            ObjectId = objectId,
            DisplayName = displayName,
            Email = email,
            Role = matchedRole,
            RawRoles = rawRoles
        });
    }

    // GET /api/auth/users
    // 지금까지 실제로 로그인해서 역할이 확인된 적 있는 계정 전체 목록.
    // 사람 선택이 필요한 화면(일정 추가 폼 등)에서 목업 대신 이걸 쓴다.
    [HttpGet("users")]
    public async Task<ActionResult<List<RegisteredUserDto>>> GetRegisteredUsers()
    {
        var users = await _userDirectory.GetAllAsync();
        return Ok(users);
    }
}
