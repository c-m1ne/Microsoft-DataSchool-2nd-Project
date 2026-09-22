namespace FashionAiDashboard.Client.Models;

public enum UserRole
{
    Md,
    Designer,
    Marketer,
    Scm,
    Executive
}

public class UserAccount
{
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public UserRole Role { get; set; }
    public string DisplayName { get; set; } = "";
    public string Title { get; set; } = "";
    public string Initial { get; set; } = "";

    // Entra 토큰의 oid 클레임(=백엔드 UserProfileDto.ObjectId). 채팅에서 "내가 보낸 메시지인지"
    // 판단하는 등 실제 계정 식별이 필요한 곳에서 쓴다. 목업 로그인 경로에서는 비어있을 수 있다.
    public string ObjectId { get; set; } = "";
}