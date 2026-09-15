using FashionAiDashboard.Client.Models;

namespace FashionAiDashboard.Client.Services;

public interface IAuthService
{
    Task<AuthResult> LoginAsync(string username, string password);
}

public class AuthResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public UserAccount? User { get; set; }
}