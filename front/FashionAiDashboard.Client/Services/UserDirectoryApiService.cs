using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using FashionAiDashboard.Client.Models;

namespace FashionAiDashboard.Client.Services;

internal class RegisteredUserApiDto
{
    [JsonPropertyName("objectId")] public string ObjectId { get; set; } = "";
    [JsonPropertyName("displayName")] public string DisplayName { get; set; } = "";
    [JsonPropertyName("role")] public string Role { get; set; } = "";
}

// 일정 추가 폼의 "작성자" 선택지 등을 목업이 아니라 실제로 로그인해서 역할이 확인된
// 계정으로만 채우기 위한 서비스. 백엔드 AuthController.GetMe()가 로그인마다
// app.registered_user에 upsert해두므로, 새 계정이 로그인할 때마다 이 목록도 자동으로 늘어난다.
public class UserDirectoryApiService
{
    public async Task<List<RegisteredUser>> GetRegisteredUsersAsync()
    {
        try
        {
            var token = await TokenProvider.GetAccessTokenAsync();
            if (string.IsNullOrEmpty(token))
            {
                System.Diagnostics.Debug.WriteLine("[UserDirectoryApiService] 액세스 토큰이 없어 호출을 건너뜀");
                return new List<RegisteredUser>();
            }

            using var http = new HttpClient { BaseAddress = new Uri(AuthConfig.ApiBaseUrl), Timeout = TimeSpan.FromSeconds(10) };
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var dtos = await http.GetFromJsonAsync<List<RegisteredUserApiDto>>("/api/auth/users");
            return dtos?.Select(d => new RegisteredUser
            {
                ObjectId = d.ObjectId,
                DisplayName = d.DisplayName,
                Role = d.Role
            }).ToList() ?? new List<RegisteredUser>();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            System.Diagnostics.Debug.WriteLine($"[UserDirectoryApiService] 등록된 사용자 조회 실패: {ex.Message}");
            return new List<RegisteredUser>();
        }
    }
}
