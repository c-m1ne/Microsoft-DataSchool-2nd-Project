using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using FashionAiDashboard.Client.Models;
using Microsoft.Identity.Client;

namespace FashionAiDashboard.Client.Services;

// 백엔드 AuthController.GetMe()의 UserProfileDto와 JSON 필드를 맞춘 응답 모델
// (ASP.NET Core 기본 camelCase 직렬화 기준).
internal class BackendProfileDto
{
    [JsonPropertyName("objectId")] public string ObjectId { get; set; } = "";
    [JsonPropertyName("displayName")] public string DisplayName { get; set; } = "";
    [JsonPropertyName("email")] public string Email { get; set; } = "";
    [JsonPropertyName("role")] public string? Role { get; set; }
    [JsonPropertyName("rawRoles")] public List<string> RawRoles { get; set; } = new();
}

public class EntraAuthService : IAuthService
{
    // MSAL 클라이언트는 앱 전체에서 하나만 쓴다 (MsalClientProvider 참고) —
    // 로그인 때 캐시된 계정을 TokenProvider 등 다른 곳에서도 그대로 찾을 수 있어야 하기 때문.
    private IPublicClientApplication Pca => MsalClientProvider.Instance;

    public async Task<AuthResult> LoginAsync()
    {
        try
        {
            AuthenticationResult authResult;

            var accounts = await Pca.GetAccountsAsync();
            var existingAccount = accounts.FirstOrDefault();

            try
            {
                if (existingAccount is not null)
                {
                    // 이전에 로그인한 계정이 있으면 조용히(브라우저 창 없이) 토큰 재사용/갱신 시도
                    authResult = await Pca.AcquireTokenSilent(AuthConfig.Scopes, existingAccount).ExecuteAsync();
                }
                else
                {
                    authResult = await AcquireInteractiveAsync();
                }
            }
            catch (MsalUiRequiredException)
            {
                // 조용한 갱신이 실패하면(토큰 만료/철회 등) 대화형 로그인으로 폴백
                authResult = await AcquireInteractiveAsync();
            }

            var profile = await FetchProfileAsync(authResult.AccessToken);

            if (profile is null)
            {
                return new AuthResult { Success = false, ErrorMessage = "백엔드에서 프로필 정보를 가져오지 못했습니다." };
            }

            if (profile.Role is null)
            {
                // 토큰 검증 자체는 성공했지만 Entra 앱 역할이 아직 배정 안 된 경우.
                return new AuthResult
                {
                    Success = false,
                    ErrorMessage = "이 계정에는 아직 역할(Md/Designer/Marketer/Scm/Executive)이 배정되지 않았습니다. 관리자에게 요청해주세요."
                };
            }

            var role = Enum.Parse<UserRole>(profile.Role);
            var user = new UserAccount
            {
                Username = profile.Email,
                Role = role,
                DisplayName = string.IsNullOrWhiteSpace(profile.DisplayName) ? profile.Email : profile.DisplayName,
                // TODO: 실제 직함은 Entra 토큰 클레임에 없음 — 필요하면 Microsoft Graph 호출(User.Read)로 jobTitle을 추가로 가져와야 한다.
                Title = profile.Role,
                Initial = string.IsNullOrEmpty(profile.DisplayName) ? "?" : profile.DisplayName[..1],
                ObjectId = profile.ObjectId
            };

            return new AuthResult { Success = true, User = user };
        }
        catch (MsalClientException ex) when (ex.ErrorCode == "authentication_canceled")
        {
            return new AuthResult { Success = false, ErrorMessage = "로그인이 취소되었습니다." };
        }
        catch (Exception ex)
        {
            return new AuthResult { Success = false, ErrorMessage = $"로그인 실패: {ex.Message}" };
        }
    }

    private Task<AuthenticationResult> AcquireInteractiveAsync()
    {
        // SelectAccount: 로그아웃 후 다시 로그인할 때 이전 계정으로 자동 통과하지 않고 계정 선택/입력을 받는다.
        var builder = Pca.AcquireTokenInteractive(AuthConfig.Scopes)
            .WithPrompt(Prompt.SelectAccount);

#if IOS
        // iOS: 시스템 브라우저(ASWebAuthenticationSession)를 임시(ephemeral) 세션으로 띄워서 Safari의
        // Microsoft 로그인 쿠키를 공유하지 않는다 — 로그아웃 후 쿠키 때문에 비밀번호 입력 없이 다시
        // 들어가는 걸 막는다. (부수효과로 "…을(를) 사용하여 로그인하려고 합니다" 확인창도 안 뜬다)
        builder = builder.WithSystemWebViewOptions(new SystemWebViewOptions { iOSHidePrivacyPrompt = true });
#endif

#if IOS || MACCATALYST
        builder = builder.WithParentActivityOrWindow(
            Platform.GetCurrentUIViewController() ?? throw new InvalidOperationException("현재 UIViewController를 찾을 수 없습니다."));
#endif

        return builder.ExecuteAsync();
    }

    private static async Task<BackendProfileDto?> FetchProfileAsync(string accessToken)
    {
        using var http = new HttpClient { BaseAddress = new Uri(AuthConfig.ApiBaseUrl) };
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var response = await http.GetAsync("/api/auth/me");
        if (!response.IsSuccessStatusCode) return null;

        return await response.Content.ReadFromJsonAsync<BackendProfileDto>();
    }
}
