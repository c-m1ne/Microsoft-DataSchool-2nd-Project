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
}