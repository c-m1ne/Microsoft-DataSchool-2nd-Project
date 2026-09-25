using System.Net.Http.Json;
using System.Text.Json.Serialization;
using FashionAiDashboard.Client.Models;

namespace FashionAiDashboard.Client.Services;

internal record PolicyChatTurnApiDto(
    [property: JsonPropertyName("isUser")] bool IsUser,
    [property: JsonPropertyName("text")] string Text);

internal record PolicyAskApiRequest(
    [property: JsonPropertyName("question")] string Question,
    [property: JsonPropertyName("history")] List<PolicyChatTurnApiDto>? History);

internal class PolicyAskApiResponse
{
    [JsonPropertyName("answer")] public string Answer { get; set; } = "";
    [JsonPropertyName("sources")] public List<string> Sources { get; set; } = new();
}

public class PolicyChatApiService : IPolicyChatApiService
{
    private const string Screen = "데이터 조회";

    public async Task<string?> AskAsync(string question, IEnumerable<PolicyChatMessage> history)
    {
        const string url = "/api/lookup/ask";
        var sw = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            var http = await SharedApiHttpClient.GetAsync("PolicyChatApiService");
            if (http is null) return null;

            // 최근 8턴만 보내면 충분 — 백엔드도 같은 개수만 반영한다.
            var historyDto = history.TakeLast(8).Select(m => new PolicyChatTurnApiDto(m.IsUser, m.Text)).ToList();
            var response = await http.PostAsJsonAsync(url, new PolicyAskApiRequest(question, historyDto));

            sw.Stop();
            if (!response.IsSuccessStatusCode)
            {
                ApiCallLogService.Log(Screen, "POST", url, false, $"{(int)response.StatusCode} {response.StatusCode}", sw.ElapsedMilliseconds);
                return null;
            }

            var dto = await response.Content.ReadFromJsonAsync<PolicyAskApiResponse>();
            ApiCallLogService.Log(Screen, "POST", url, true, "OK", sw.ElapsedMilliseconds);
            return string.IsNullOrWhiteSpace(dto?.Answer) ? null : dto.Answer;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            sw.Stop();
            ApiCallLogService.Log(Screen, "POST", url, false, ex.Message, sw.ElapsedMilliseconds);
            System.Diagnostics.Debug.WriteLine($"[PolicyChatApiService] 질의 실패: {ex.Message}");
            return null;
        }
    }
}
