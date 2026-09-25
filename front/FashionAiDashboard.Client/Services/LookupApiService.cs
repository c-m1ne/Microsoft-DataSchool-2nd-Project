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
    private const string Screen = "데이터 조회";

    public async Task<List<LookupQuestion>> GetQuestionsAsync()
    {
        const string url = "/api/lookup/questions";
        try
        {
            var http = await SharedApiHttpClient.GetAsync("LookupApiService");
            if (http is null) return new List<LookupQuestion>();

            var dtos = await ApiCallLogService.TrackAsync(Screen, "GET", url,
                () => http.GetFromJsonAsync<List<LookupQuestionApiDto>>(url));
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
        const string url = "/api/lookup/run";
        var sw = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            var http = await SharedApiHttpClient.GetAsync("LookupApiService");
            if (http is null) return new LookupRunResult();

            var response = await http.PostAsJsonAsync(url, new LookupRunApiRequest(questionId, period));
            if (!response.IsSuccessStatusCode)
            {
                sw.Stop();
                ApiCallLogService.Log(Screen, "POST", $"{url} ({questionId})", false, $"{(int)response.StatusCode} {response.StatusCode}", sw.ElapsedMilliseconds);
                return new LookupRunResult();
            }

            var dto = await response.Content.ReadFromJsonAsync<LookupResponseApiDto>();
            sw.Stop();
            ApiCallLogService.Log(Screen, "POST", $"{url} ({questionId})", true, "OK", sw.ElapsedMilliseconds);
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
            sw.Stop();
            ApiCallLogService.Log(Screen, "POST", $"{url} ({questionId})", false, ex.Message, sw.ElapsedMilliseconds);
            System.Diagnostics.Debug.WriteLine($"[LookupApiService] {questionId} 조회 실패: {ex.Message}");
            return new LookupRunResult();
        }
    }
}
