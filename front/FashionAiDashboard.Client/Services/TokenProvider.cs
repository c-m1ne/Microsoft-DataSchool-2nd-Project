using Microsoft.Identity.Client;

namespace FashionAiDashboard.Client.Services;

// 로그인 이후 [Authorize]가 붙은 백엔드 API(예: ChatController)를 호출할 때
// Authorization: Bearer 헤더에 실을 액세스 토큰을 "조용히"(브라우저 창 없이) 재발급받는 헬퍼.
//
// MsalClientProvider.Instance로 EntraAuthService와 같은 MSAL 클라이언트를 공유해야
// 로그인 때 캐시된 계정을 여기서도 찾을 수 있다 — 별도 인스턴스를 새로 만들면 항상
// 계정을 못 찾아서(로그인 직후인데도) 조용한 재발급이 실패한다.
//
// 여기서는 대화형 로그인을 새로 띄우지 않는다 — 로그인 자체는 AuthFlowPage에서만 일어나고,
// 여기서는 이미 로그인된 세션의 토큰을 재사용/갱신만 한다. 계정이 없거나 조용한 갱신이
// 실패하면 null을 반환하고, 호출한 쪽(ChatApiService 등)이 "백엔드 연결 실패"와 동일하게 처리한다.
public static class TokenProvider
{
    // 2026-09-26: 화면(예측대조/데이터조회)이 API를 부를 때마다 이 메서드를 호출하는데,
    // AcquireTokenSilent가 매번 캐시된 토큰이어도 계정 조회 + MSAL 내부 처리를 다시 거치느라
    // 체감 지연이 쌓였다. 토큰 자체는 보통 수십 분간 유효하므로, 만료 5분 전까지는
    // 메모리에 들고 있다가 그대로 재사용한다.
    private static string? _cachedToken;
    private static DateTimeOffset _cachedExpiresOn;
    private static readonly SemaphoreSlim _lock = new(1, 1);

    // 로그아웃 시 메모리에 들고 있던 토큰도 버린다 — 안 그러면 다른 계정으로 다시 로그인해도
    // 만료 전까지 이전 사용자의 토큰으로 API를 호출하게 된다.
    public static void Clear()
    {
        _cachedToken = null;
        _cachedExpiresOn = default;
    }

    public static async Task<string?> GetAccessTokenAsync()
    {
        if (_cachedToken is not null && DateTimeOffset.UtcNow < _cachedExpiresOn.AddMinutes(-5))
            return _cachedToken;

        await _lock.WaitAsync();
        try
        {
            // 락 대기 중에 다른 호출이 이미 갱신했을 수 있으니 다시 확인.
            if (_cachedToken is not null && DateTimeOffset.UtcNow < _cachedExpiresOn.AddMinutes(-5))
                return _cachedToken;

            var pca = MsalClientProvider.Instance;
            var accounts = await pca.GetAccountsAsync();
            var account = accounts.FirstOrDefault();
            if (account is null)
                return null;

            var result = await pca.AcquireTokenSilent(AuthConfig.Scopes, account).ExecuteAsync();
            _cachedToken = result.AccessToken;
            _cachedExpiresOn = result.ExpiresOn;
            return _cachedToken;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[TokenProvider] 토큰 조용히 갱신 실패: {ex.Message}");
            return null;
        }
        finally
        {
            _lock.Release();
        }
    }
}
