using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using FashionAiDashboard.Client.Models;

namespace FashionAiDashboard.Client.Services;

// 백엔드 ChatController / ChatMessageDto와 필드명을 맞춘 응답 모델
// (ASP.NET Core 기본 camelCase 직렬화 기준).
internal class ChatMessageApiDto
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("senderId")] public string SenderId { get; set; } = "";
    [JsonPropertyName("senderName")] public string SenderName { get; set; } = "";
    [JsonPropertyName("recipientKey")] public string RecipientKey { get; set; } = "";
    [JsonPropertyName("text")] public string Text { get; set; } = "";
    [JsonPropertyName("sentAt")] public DateTime SentAt { get; set; }
}

internal record SendChatMessageApiRequest(string Text);

// 협업허브 채팅의 실제 백엔드 연동 — ChatController(GET/POST /api/chat/{recipientKey})를 호출한다.
// [Authorize]가 붙어 있으므로 매 요청마다 TokenProvider로 액세스 토큰을 조용히 받아와 실어 보낸다.
public class ChatApiService
{
    // 실패 원인을 화면에도 바로 보여줄 수 있도록 마지막 오류 메시지를 남겨둔다
    // (백엔드 꺼짐/미인증/마이그레이션 미적용 등 원인이 제각각이라 로그만으로는 사용자가 확인하기 어려움).
    public string? LastErrorMessage { get; private set; }

    public async Task<List<ChatMessage>> GetThreadAsync(string recipientKey)
    {
        LastErrorMessage = null;
        try
        {
            using var http = await CreateAuthorizedHttpClientAsync();
            if (http is null) return new List<ChatMessage>();

            var response = await http.GetAsync($"/api/chat/{Uri.EscapeDataString(recipientKey)}");
            if (!response.IsSuccessStatusCode)
            {
                LastErrorMessage = $"대화 조회 실패 (서버 응답 {(int)response.StatusCode})";
                System.Diagnostics.Debug.WriteLine($"[ChatApiService] {LastErrorMessage}");
                return new List<ChatMessage>();
            }

            var dtos = await response.Content.ReadFromJsonAsync<List<ChatMessageApiDto>>();
            return dtos?.Select(ToModel).ToList() ?? new List<ChatMessage>();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            LastErrorMessage = $"백엔드에 연결할 수 없습니다: {ex.Message}";
            System.Diagnostics.Debug.WriteLine($"[ChatApiService] 대화 조회 실패: {ex.Message}");
            return new List<ChatMessage>();
        }
    }

    public async Task<ChatMessage?> SendAsync(string recipientKey, string text)
    {
        LastErrorMessage = null;
        try
        {
            using var http = await CreateAuthorizedHttpClientAsync();
            if (http is null) return null;

            var response = await http.PostAsJsonAsync($"/api/chat/{Uri.EscapeDataString(recipientKey)}", new SendChatMessageApiRequest(text));
            if (!response.IsSuccessStatusCode)
            {
                LastErrorMessage = $"메시지 전송 실패 (서버 응답 {(int)response.StatusCode})";
                System.Diagnostics.Debug.WriteLine($"[ChatApiService] {LastErrorMessage}");
                return null;
            }

            var dto = await response.Content.ReadFromJsonAsync<ChatMessageApiDto>();
            return dto is null ? null : ToModel(dto);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            LastErrorMessage = $"백엔드에 연결할 수 없습니다: {ex.Message}";
            System.Diagnostics.Debug.WriteLine($"[ChatApiService] 메시지 전송 실패: {ex.Message}");
            return null;
        }
    }

    private async Task<HttpClient?> CreateAuthorizedHttpClientAsync()
    {
        var token = await TokenProvider.GetAccessTokenAsync();
        if (string.IsNullOrEmpty(token))
        {
            LastErrorMessage = "로그인 세션을 찾을 수 없습니다 — 다시 로그인해주세요.";
            System.Diagnostics.Debug.WriteLine("[ChatApiService] 액세스 토큰이 없어 호출을 건너뜀 (로그인 세션 만료?)");
            return null;
        }

        var http = new HttpClient { BaseAddress = new Uri(AuthConfig.ApiBaseUrl), Timeout = TimeSpan.FromSeconds(10) };
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return http;
    }

    private static ChatMessage ToModel(ChatMessageApiDto dto)
    {
        var myObjectId = CurrentUserService.Current?.ObjectId ?? "";
        return new ChatMessage
        {
            IsFromMe = !string.IsNullOrEmpty(myObjectId) && dto.SenderId == myObjectId,
            Text = dto.Text,
            TimeText = FormatKorean(dto.SentAt.ToLocalTime())
        };
    }

    private static string FormatKorean(DateTime dt)
    {
        var period = dt.Hour < 12 ? "오전" : "오후";
        var hour12 = dt.Hour % 12;
        if (hour12 == 0) hour12 = 12;
        return $"{period} {hour12}:{dt.Minute:00}";
    }
}
