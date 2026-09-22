using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using FashionAiDashboard.Client.Models;

namespace FashionAiDashboard.Client.Services;

// 백엔드 ReorderController / ReorderRecommendationDto와 필드명을 맞춘 응답 모델
// (ASP.NET Core 기본 camelCase 직렬화 기준). Status만 문자열이라 프론트 enum으로 변환해야 함.
internal class ReorderRecommendationApiDto
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("skuCode")] public string SkuCode { get; set; } = "";
    [JsonPropertyName("styleName")] public string StyleName { get; set; } = "";
    [JsonPropertyName("categoryCode")] public string CategoryCode { get; set; } = "";
    [JsonPropertyName("colorCode")] public string ColorCode { get; set; } = "";
    [JsonPropertyName("size")] public string Size { get; set; } = "";
    [JsonPropertyName("popularityTier")] public string PopularityTier { get; set; } = "";
    [JsonPropertyName("riskScore")] public double RiskScore { get; set; }
    [JsonPropertyName("predictedDemand")] public int PredictedDemand { get; set; }
    [JsonPropertyName("recommendedQty")] public int RecommendedQty { get; set; }
    [JsonPropertyName("status")] public string Status { get; set; } = "Pending";
    [JsonPropertyName("createdAt")] public DateTime CreatedAt { get; set; }
    [JsonPropertyName("decidedAt")] public DateTime? DecidedAt { get; set; }
    [JsonPropertyName("rejectionReason")] public string RejectionReason { get; set; } = "";
    [JsonPropertyName("stockUrgency")] public double StockUrgency { get; set; }
    [JsonPropertyName("popularityWeight")] public double PopularityWeight { get; set; }
    [JsonPropertyName("availableQty")] public int AvailableQty { get; set; }
    [JsonPropertyName("reservedQty")] public int ReservedQty { get; set; }
    [JsonPropertyName("safetyStock")] public int SafetyStock { get; set; }
    [JsonPropertyName("reorderPoint")] public int ReorderPoint { get; set; }
    [JsonPropertyName("recentSales")] public List<int> RecentSales { get; set; } = new();
}

internal record RejectApiRequest(string Reason);

public class ReorderApiService : IReorderDataService
{
    public async Task<List<ReorderRecommendation>> GetReorderRecommendationsAsync()
    {
        try
        {
            using var http = await CreateAuthorizedHttpClientAsync();
            if (http is null) return new List<ReorderRecommendation>();

            var dtos = await http.GetFromJsonAsync<List<ReorderRecommendationApiDto>>("/api/reorder");
            return dtos?.Select(ToModel).ToList() ?? new List<ReorderRecommendation>();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            // 백엔드 연결 실패/타임아웃 — 조용히 빈 목록을 반환하는 대신 로그만 남기고
            // 빈 목록을 준다. 화면은 "데이터 없음"으로 보이게 되어 있다.
            System.Diagnostics.Debug.WriteLine($"[ReorderApiService] 목록 조회 실패: {ex.Message}");
            return new List<ReorderRecommendation>();
        }
    }

    public async Task<ReorderRecommendation?> ApproveAsync(int id)
    {
        try
        {
            using var http = await CreateAuthorizedHttpClientAsync();
            if (http is null) return null;

            var response = await http.PostAsync($"/api/reorder/{id}/approve", content: null);
            if (!response.IsSuccessStatusCode) return null;

            var dto = await response.Content.ReadFromJsonAsync<ReorderRecommendationApiDto>();
            return dto is null ? null : ToModel(dto);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            // 백엔드가 꺼져 있거나 응답이 없으면 null을 반환해서
            // ViewModel이 "처리에 실패했습니다" 오류를 화면에 띄우게 한다.
            System.Diagnostics.Debug.WriteLine($"[ReorderApiService] 승인 실패: {ex.Message}");
            return null;
        }
    }

    public async Task<ReorderRecommendation?> RejectAsync(int id, string reason)
    {
        try
        {
            using var http = await CreateAuthorizedHttpClientAsync();
            if (http is null) return null;

            var response = await http.PostAsJsonAsync($"/api/reorder/{id}/reject", new RejectApiRequest(reason));
            if (!response.IsSuccessStatusCode) return null;

            var dto = await response.Content.ReadFromJsonAsync<ReorderRecommendationApiDto>();
            return dto is null ? null : ToModel(dto);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            System.Diagnostics.Debug.WriteLine($"[ReorderApiService] 반려 실패: {ex.Message}");
            return null;
        }
    }

    private async Task<HttpClient?> CreateAuthorizedHttpClientAsync()
    {
        var token = await TokenProvider.GetAccessTokenAsync();
        if (string.IsNullOrEmpty(token))
        {
            System.Diagnostics.Debug.WriteLine("[ReorderApiService] 액세스 토큰이 없어 호출을 건너뜀 (로그인 세션 만료?)");
            return null;
        }

        var http = new HttpClient { BaseAddress = new Uri(AuthConfig.ApiBaseUrl), Timeout = TimeSpan.FromSeconds(10) };
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return http;
    }

    private static ReorderRecommendation ToModel(ReorderRecommendationApiDto dto) => new()
    {
        Id = dto.Id,
        SkuCode = dto.SkuCode,
        StyleName = dto.StyleName,
        CategoryCode = dto.CategoryCode,
        ColorCode = dto.ColorCode,
        Size = dto.Size,
        PopularityTier = dto.PopularityTier,
        RiskScore = dto.RiskScore,
        PredictedDemand = dto.PredictedDemand,
        RecommendedQty = dto.RecommendedQty,
        Status = Enum.TryParse<RecommendationStatus>(dto.Status, out var s) ? s : RecommendationStatus.Pending,
        CreatedAt = dto.CreatedAt,
        DecidedAt = dto.DecidedAt,
        RejectionReason = dto.RejectionReason,
        StockUrgency = dto.StockUrgency,
        PopularityWeight = dto.PopularityWeight,
        AvailableQty = dto.AvailableQty,
        ReservedQty = dto.ReservedQty,
        SafetyStock = dto.SafetyStock,
        ReorderPoint = dto.ReorderPoint,
        RecentSales = dto.RecentSales
    };
}
