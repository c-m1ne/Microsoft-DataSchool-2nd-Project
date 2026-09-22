using System.Text.Json.Serialization;

namespace FashionAiDashboard.Client.Models;

// 백엔드 PowerBiController.GetEmbedInfo() 응답과 필드명을 맞춘 모델
// (ASP.NET Core 기본 camelCase 직렬화 기준).
public class PowerBiEmbedInfo
{
    [JsonPropertyName("embedUrl")] public string EmbedUrl { get; set; } = "";
    [JsonPropertyName("embedToken")] public string EmbedToken { get; set; } = "";
    [JsonPropertyName("reportId")] public string ReportId { get; set; } = "";
    [JsonPropertyName("tokenExpiresAt")] public DateTime TokenExpiresAt { get; set; }
}
