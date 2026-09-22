using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using FashionAiDashboard.Client.Models;

namespace FashionAiDashboard.Client.Services;

internal class CollabHubPostApiDto
{
    [JsonPropertyName("id")] public Guid Id { get; set; }
    [JsonPropertyName("message")] public string? Message { get; set; }
    [JsonPropertyName("postType")] public string PostType { get; set; } = "Approved";
    [JsonPropertyName("relatedSkuCode")] public string? RelatedSkuCode { get; set; }
    [JsonPropertyName("relatedRecordId")] public string? RelatedRecordId { get; set; }
    [JsonPropertyName("approvedBy")] public string? ApprovedBy { get; set; }
    [JsonPropertyName("createdAt")] public DateTime? CreatedAt { get; set; }
}

// 협업허브 게시판의 "시스템 알림" 소스 — Power Automate가 ReorderRecommendation
// 승인/반려 처리 뒤 CollabHubPost 테이블에 남긴 로그를 읽기 전용으로 가져온다.
// DataverseReorderApiService와 동일한 패턴: 첫 호출이 느릴 수 있어 타임아웃을 넉넉히 둔다
// (Dataverse 왕복이 20초를 넘긴 사례가 있었음 — DataverseReorderApiService.cs 주석 참고).
public class CollabHubPostApiService
{
    public async Task<List<CollabHubPostRecord>> GetPostsAsync()
    {
        try
        {
            using var http = await CreateAuthorizedHttpClientAsync();
            if (http is null) return new List<CollabHubPostRecord>();

            var dtos = await http.GetFromJsonAsync<List<CollabHubPostApiDto>>("/api/dataverse/collabhub-posts");
            return dtos?.Select(ToModel).ToList() ?? new List<CollabHubPostRecord>();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            System.Diagnostics.Debug.WriteLine($"[CollabHubPostApiService] 목록 조회 실패: {ex.Message}");
            return new List<CollabHubPostRecord>();
        }
    }

    private async Task<HttpClient?> CreateAuthorizedHttpClientAsync()
    {
        var token = await TokenProvider.GetAccessTokenAsync();
        if (string.IsNullOrEmpty(token))
        {
            System.Diagnostics.Debug.WriteLine("[CollabHubPostApiService] 액세스 토큰이 없어 호출을 건너뜀 (로그인 세션 만료?)");
            return null;
        }

        var http = new HttpClient { BaseAddress = new Uri(AuthConfig.ApiBaseUrl), Timeout = TimeSpan.FromSeconds(40) };
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return http;
    }

    private static CollabHubPostRecord ToModel(CollabHubPostApiDto dto) => new()
    {
        Id = dto.Id,
        Message = dto.Message,
        PostType = dto.PostType,
        RelatedSkuCode = dto.RelatedSkuCode,
        RelatedRecordId = dto.RelatedRecordId,
        ApprovedBy = dto.ApprovedBy,
        CreatedAt = dto.CreatedAt
    };
}
