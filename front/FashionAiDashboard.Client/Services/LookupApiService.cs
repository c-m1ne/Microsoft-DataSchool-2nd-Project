using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using FashionAiDashboard.Client.Models;

namespace FashionAiDashboard.Client.Services;

internal class LookupQuestionApiDto
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
}

internal record LookupRunApiRequest(
    [property: JsonPropertyName("questionId")] string QuestionId,
    [property: JsonPropertyName("period")] string? Period);

internal class LookupRowApiDto
{
    [JsonPropertyName("label")] public string Label { get; set; } = "";
    [JsonPropertyName("values")] public List<string> Values { get; set; } = new();
}

internal class LookupResponseApiDto
{
    [JsonPropertyName("type")] public string Type { get; set; } = "data";
    [JsonPropertyName("rows")] public List<LookupRowApiDto> Rows { get; set; } = new();
    [JsonPropertyName("summary")] public string? Summary { get; set; }
    [JsonPropertyName("warnings")] public List<string> Warnings { get; set; } = new();
}

public class LookupApiService : ILookupDataService
{
    public async Task<List<LookupQuestion>> GetQuestionsAsync()
    {
        try
        {
            using var http = await CreateAuthorizedHttpClientAsync();
            if (http is null) return new List<LookupQuestion>();

            var dtos = await http.GetFromJsonAsync<List<LookupQuestionApiDto>>("/api/lookup/questions");
            return dtos?.Select(d => new LookupQuestion { Id = d.Id, Title = d.Title }).ToList() ?? new List<LookupQuestion>();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            System.Diagnostics.Debug.WriteLine($"[LookupApiService] 질문 목록 조회 실패: {ex.Message}");
            return new List<LookupQuestion>();
        }
    }

    public async Task<LookupRunResult> RunAsync(string questionId, string? period = null)
    {
        try
        {
            using var http = await CreateAuthorizedHttpClientAsync();
            if (http is null) return new LookupRunResult();

            var response = await http.PostAsJsonAsync("/api/lookup/run", new LookupRunApiRequest(questionId, period));
            if (!response.IsSuccessStatusCode) return new LookupRunResult();

            var dto = await response.Content.ReadFromJsonAsync<LookupResponseApiDto>();
            if (dto is null) return new LookupRunResult();

            return new LookupRunResult
            {
                // 자연어 질의(values[1..])는 아직 없어서, 첫 번째 값만 기존 LookupResultRow.Value로 씀
                // (백엔드 응답 비고: "label · values[0]로 그대로 채울 수 있다").
                Rows = dto.Rows.Select(r => new LookupResultRow { Label = r.Label, Value = r.Values.Count > 0 ? r.Values[0] : "" }).ToList(),
                Warnings = dto.Warnings,
                Summary = dto.Summary
            };
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            System.Diagnostics.Debug.WriteLine($"[LookupApiService] {questionId} 조회 실패: {ex.Message}");
            return new LookupRunResult();
        }
    }

    private async Task<HttpClient?> CreateAuthorizedHttpClientAsync()
    {
        var token = await TokenProvider.GetAccessTokenAsync();
        if (string.IsNullOrEmpty(token))
        {
            System.Diagnostics.Debug.WriteLine("[LookupApiService] 액세스 토큰이 없어 호출을 건너뜀 (로그인 세션 만료?)");
            return null;
        }

        var http = new HttpClient { BaseAddress = new Uri(AuthConfig.ApiBaseUrl), Timeout = TimeSpan.FromSeconds(15) };
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return http;
    }
}
