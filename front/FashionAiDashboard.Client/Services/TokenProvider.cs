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
    public static async Task<string?> GetAccessTokenAsync()
    {
        try
        {
            var pca = MsalClientProvider.Instance;
            var accounts = await pca.GetAccountsAsync();
            var account = accounts.FirstOrDefault();
            if (account is null)
                return null;

            var result = await pca.AcquireTokenSilent(AuthConfig.Scopes, account).ExecuteAsync();
            return result.AccessToken;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[TokenProvider] 토큰 조용히 갱신 실패: {ex.Message}");
            return null;
        }
    }
}
