namespace FashionAiDashboard.Api.Models;

public class PowerBiEmbedInfo
{
    public string EmbedUrl { get; set; } = "";
    public string EmbedToken { get; set; } = "";
    public string ReportId { get; set; } = "";
    public DateTime TokenExpiresAt { get; set; }
}
