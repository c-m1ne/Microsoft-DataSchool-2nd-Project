using FashionAiDashboard.Client.Models;

namespace FashionAiDashboard.Client.Services;

// EntraAuthService(MSAL)로 교체된 뒤로는 기본 흐름에서 쓰이지 않는다.
// 백엔드/네트워크 없이 UI만 빠르게 확인하고 싶을 때 AuthViewModel 생성자에
// 임시로 주입해서 쓰는 용도로만 남겨둔다.
public class MockAuthService : IAuthService
{
    private static readonly UserAccount _demoAccount =
        new() { Username = "team51", Role = UserRole.Md, DisplayName = "이서연", Title = "메인 MD", Initial = "이" };

    public async Task<AuthResult> LoginAsync()
    {
        await Task.Delay(500);
        return new AuthResult { Success = true, User = _demoAccount };
    }
}
