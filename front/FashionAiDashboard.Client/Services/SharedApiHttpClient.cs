using System.Net.Http.Headers;

namespace FashionAiDashboard.Client.Services;

// 2026-09-26: ForecastApiService/LookupApiService가 호출마다 new HttpClient(...)를 새로
// 만들던 걸 하나로 공유하도록 정리 — 매번 TLS 연결을 새로 맺느라 화면 전환이 느려지고,
// 타이밍에 따라 간헐적으로 응답이 늦게 와서 "데이터를 가져오지 못했습니다"로 보이던
// 원인 중 하나였다. 토큰만 매 호출 갱신하고, 커넥션은 재사용한다.
public static class SharedApiHttpClient
{
    private static readonly HttpClient _http = new()
    {
        BaseAddress = new Uri(AuthConfig.ApiBaseUrl),
        Timeout = TimeSpan.FromSeconds(20)
    };

    public static async Task<HttpClient?> GetAsync(string logTag)
    {
        var token = await TokenProvider.GetAccessTokenAsync();
        if (string.IsNullOrEmpty(token))
        {
            System.Diagnostics.Debug.WriteLine($"[{logTag}] 액세스 토큰이 없어 호출을 건너뜀 (로그인 세션 만료?)");
            return null;
        }

        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return _http;
    }
}
