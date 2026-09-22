using FashionAiDashboard.Client.Models;

namespace FashionAiDashboard.Client.Services;

public interface IAuthService
{
    // MSAL은 아이디/비밀번호를 직접 받지 않고 대화형(브라우저/시스템 로그인 창) 흐름으로
    // 로그인하므로 파라미터가 없다. MockAuthService만 예외적으로 테스트 계정을 내부에 갖고 있다.
    Task<AuthResult> LoginAsync();
}

public class AuthResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public UserAccount? User { get; set; }
}
