namespace FashionAiDashboard.Api.Models.Auth;

// 프론트 UserAccount(Models/AuthModels.cs)의 로그인 이후 대체용 응답.
// Password/Username 같은 자격 증명 필드는 더 이상 없고, Entra ID 토큰 클레임에서
// 뽑아낸 정보로 채운다.
public class UserProfileDto
{
    public string ObjectId { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Email { get; set; } = "";

    // 프론트 UserRole enum(Md/Designer/Marketer/Scm/Executive) 문자열과 1:1 대응.
    // 토큰에 앱 역할이 없거나(아직 배정 안 됨) 여러 개면 null — 그 경우 프론트에서
    // "관리자에게 역할 배정을 요청하세요" 같은 안내를 보여줘야 한다.
    public string? Role { get; set; }

    // 디버깅/관리자 확인용 — 토큰에 실제로 들어있는 모든 앱 역할 원본.
    public List<string> RawRoles { get; set; } = new();
}
