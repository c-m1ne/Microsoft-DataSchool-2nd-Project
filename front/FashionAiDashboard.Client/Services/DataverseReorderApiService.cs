using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using FashionAiDashboard.Client.Models;

namespace FashionAiDashboard.Client.Services;

// 백엔드 DataverseController / ReorderRecommendationDto와 필드명을 맞춘 응답 모델
// (ASP.NET Core 기본 camelCase 직렬화 기준). status는 백엔드 ReorderStatus enum에
// JsonStringEnumConverter를 적용해둬서 문자열("Pending"/"Approved"/"Rejected")로 내려온다.
internal class DataverseReorderRecommendationApiDto
{
    [JsonPropertyName("id")] public Guid Id { get; set; }
    [JsonPropertyName("skuCode")] public string SkuCode { get; set; } = "";
    [JsonPropertyName("predictedDemand")] public int? PredictedDemand { get; set; }
    [JsonPropertyName("recommendedQty")] public int? RecommendedQty { get; set; }
    [JsonPropertyName("riskScore")] public int? RiskScore { get; set; }
    [JsonPropertyName("status")] public string Status { get; set; } = "Pending";
    [JsonPropertyName("createdAt")] public DateTime? CreatedAt { get; set; }
    [JsonPropertyName("resolvedAt")] public DateTime? ResolvedAt { get; set; }
    [JsonPropertyName("approvedBy")] public string? ApprovedBy { get; set; }
    [JsonPropertyName("rejectionReason")] public string? RejectionReason { get; set; }
}

public class DataverseReorderApiService : IDataverseReorderService
{
    public async Task<List<DataverseReorderRecommendation>> GetReorderRecommendationsAsync()
    {
        try
        {
            using var http = await CreateAuthorizedHttpClientAsync();
            if (http is null) return new List<DataverseReorderRecommendation>();

            var dtos = await http.GetFromJsonAsync<List<DataverseReorderRecommendationApiDto>>("/api/dataverse/reorder-recommendations");
            return dtos?.Select(ToModel).ToList() ?? new List<DataverseReorderRecommendation>();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            // 백엔드 연결 실패/타임아웃 — ReorderApiService와 동일한 컨벤션으로
            // 조용히 빈 목록을 반환한다. 화면은 "대기중인 발주추천이 없습니다"로 보이게 된다.
            System.Diagnostics.Debug.WriteLine($"[DataverseReorderApiService] 목록 조회 실패: {ex.Message}");
            return new List<DataverseReorderRecommendation>();
        }
    }

    private async Task<HttpClient?> CreateAuthorizedHttpClientAsync()
    {
        var token = await TokenProvider.GetAccessTokenAsync();
        if (string.IsNullOrEmpty(token))
        {
            System.Diagnostics.Debug.WriteLine("[DataverseReorderApiService] 액세스 토큰이 없어 호출을 건너뜀 (로그인 세션 만료?)");
            return null;
        }

        // ReorderApiService(SQL)는 10초로 충분하지만, 이 호출은 백엔드가 우리 DB가 아니라
        // Dataverse Web API를 한 번 더 호출해서 응답을 받아와야 한다. 실측해보니 첫 호출은
        // 토큰 발급 + Dataverse 왕복까지 20초 넘게 걸리는 경우가 있어서(2026-09-18 확인,
        // 21.3초) 여유 있게 40초로 잡는다.
        var http = new HttpClient { BaseAddress = new Uri(AuthConfig.ApiBaseUrl), Timeout = TimeSpan.FromSeconds(40) };
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return http;
    }

    private static DataverseReorderRecommendation ToModel(DataverseReorderRecommendationApiDto dto) => new()
    {
        Id = dto.Id,
        SkuCode = dto.SkuCode,
        PredictedDemand = dto.PredictedDemand,
        RecommendedQty = dto.RecommendedQty,
        RiskScore = dto.RiskScore,
        Status = Enum.TryParse<RecommendationStatus>(dto.Status, out var s) ? s : RecommendationStatus.Pending,
        CreatedAt = dto.CreatedAt,
        ResolvedAt = dto.ResolvedAt,
        ApprovedBy = dto.ApprovedBy,
        RejectionReason = dto.RejectionReason
    };
}
