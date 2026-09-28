using Microsoft.Identity.Client;

namespace FashionAiDashboard.Client.Services;

// 앱 전체에서 MSAL PublicClientApplication은 이 인스턴스 하나만 쓴다.
//
// 왜 필요한가: EntraAuthService(로그인)와 TokenProvider(로그인 이후 API 호출용 토큰
// 재발급)가 각자 자신만의 PublicClientApplication을 새로 만들면, 로그인 때 그 인스턴스의
// 메모리 캐시에만 들어간 계정을 다른 인스턴스의 GetAccountsAsync()가 찾지 못한다.
// MacCatalyst 로컬 개발 환경은 커스텀 키체인 그룹을 쓰지 않기 때문에(Entitlements.plist
// 참고) OS 차원의 영구 캐시 공유를 기대할 수 없어서, 프로세스 내에서 인스턴스 자체를
// 공유하는 것이 유일하게 확실한 방법이다. (실제로 이걸 안 해서 채팅 기능에서
// "로그인 세션을 찾을 수 없습니다" 오류가 났었음.)
public static class MsalClientProvider
{
    private static IPublicClientApplication? _pca;

    public static IPublicClientApplication Instance => _pca ??= Build();

    private static IPublicClientApplication Build()
    {
        var builder = PublicClientApplicationBuilder
            .Create(AuthConfig.ClientId)
            .WithAuthority(AzureCloudInstance.AzurePublic, AuthConfig.TenantId)
            .WithRedirectUri(GetRedirectUri());

#if IOS
        // iOS 키체인 공유 그룹 — Platforms/iOS/Entitlements.plist의 keychain-access-groups
        // ($(AppIdentifierPrefix)com.microsoft.adalcache)와 일치해야 한다.
        // 주의: 이 호출을 빼도 MSAL은 기본값으로 같은 그룹(팀ID.com.microsoft.adalcache)을 쓰기 때문에
        // entitlement 없이는 "missing_entitlements" 에러가 난다(2026-09-28 확인) — 그래서 iOS는
        // 반드시 Apple Development 인증서(팀 ID)로 서명해야 한다 (csproj CodesignKey 참고).
        builder.WithIosKeychainSecurityGroup("com.microsoft.adalcache");
#endif
        // MacCatalyst: keychain-access-groups는 배포용 프로비저닝 프로파일이 있어야
        // 유효하므로, 로컬 개발 중에는 Entitlements.plist에서 비활성화해두고 여기서도
        // 커스텀 키체인 그룹을 지정하지 않는다 — MSAL이 앱 기본 키체인 항목을 사용한다.

        // MacCatalyst 네이티브 브로커(OSX)는 macOS Company Portal 앱으로 기기를 Intune에
        // 등록해야 동작한다 — 로컬 개발/데모 환경에는 맞지 않으므로 브로커를 사용하지 않는다.
#if ANDROID || IOS
        // TODO: iOS/Android 타깃을 추가할 때 해당 플랫폼의 브로커 구성 방식을 다시 확인할 것.
        builder.WithBroker();
#endif

        return builder.Build();
    }

    // 로그아웃: MSAL 토큰 캐시(iOS는 키체인)에서 모든 계정을 지운다. 이걸 안 하면 다음 로그인 때
    // EntraAuthService가 캐시된 계정으로 AcquireTokenSilent에 성공해서 로그인 창 없이 바로 들어간다.
    public static async Task SignOutAsync()
    {
        var pca = Instance;
        foreach (var account in await pca.GetAccountsAsync())
            await pca.RemoveAsync(account);

        TokenProvider.Clear();
    }

    private static string GetRedirectUri()
    {
#if MACCATALYST || WINDOWS
        // 브로커를 쓰지 않는 시스템 브라우저 + loopback 플로우는 커스텀 URL 스킴이 아니라
        // loopback 리디렉션 URI를 요구한다. Entra 앱 등록(Solar-Client)의
        // "모바일 및 데스크톱 애플리케이션" 플랫폼에도 정확히 "http://localhost"를
        // 추가해줘야 한다 (포트 번호 없이 등록하면 임의 포트를 모두 허용한다).
        // Windows도 브로커(WAM) 없이 동일한 시스템 브라우저 + loopback 플로우를 그대로 쓰므로
        // MacCatalyst와 같은 리디렉션 URI를 공유한다 — Entra 앱 등록을 따로 추가할 필요 없음.
        return "http://localhost";
#elif IOS
        return $"msauth.{AppInfo.PackageName}://auth";
#else
        throw new PlatformNotSupportedException("이 플랫폼용 MSAL 리디렉션 URI가 아직 정의되지 않았다.");
#endif
    }
}
