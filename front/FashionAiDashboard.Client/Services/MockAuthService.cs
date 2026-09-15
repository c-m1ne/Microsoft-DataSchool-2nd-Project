using FashionAiDashboard.Client.Models;

namespace FashionAiDashboard.Client.Services;

public class MockAuthService : IAuthService
{
    private static readonly List<UserAccount> _accounts = new()
    {
        new() { Username = "team51", Password = "1234", Role = UserRole.Md,        DisplayName = "이서연", Title = "메인 MD",              Initial = "이" },
        new() { Username = "team52", Password = "1234", Role = UserRole.Designer,  DisplayName = "박지민", Title = "Technical Designer",   Initial = "박" },
        new() { Username = "team53", Password = "1234", Role = UserRole.Marketer,  DisplayName = "최유진", Title = "Content Marketer",     Initial = "최" },
        new() { Username = "team54", Password = "1234", Role = UserRole.Scm,       DisplayName = "임재범", Title = "직진배송 풀필먼트팀장", Initial = "임" },
        new() { Username = "team55", Password = "1234", Role = UserRole.Executive, DisplayName = "김민준", Title = "Brand Lead",           Initial = "김" },
    };

    public async Task<AuthResult> LoginAsync(string username, string password)
    {
        await Task.Delay(500);

        var account = _accounts.FirstOrDefault(a =>
            string.Equals(a.Username, username, StringComparison.OrdinalIgnoreCase) &&
            a.Password == password);

        if (account is null)
            return new AuthResult { Success = false, ErrorMessage = "아이디 또는 비밀번호가 올바르지 않습니다." };

        return new AuthResult { Success = true, User = account };
    }
}