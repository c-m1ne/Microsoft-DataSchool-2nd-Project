using FashionAiDashboard.Client.Resources.Styles;

namespace FashionAiDashboard.Client.Services;

// 대시보드 전체 색 테마(다크/라이트) 전환 서비스.
// Colors.xaml(다크 기준값)은 항상 유지한 채, 라이트 선택 시에만 LightColors.xaml을
// 그 뒤에 추가로 병합해서 같은 키를 덮어쓰는 방식 — 두 팔레트를 중복 관리할 필요가 없음.
public static class ThemeService
{
    public const string Dark = "Dark";
    public const string Light = "Light";

    private const string PrefKey = "collab_dashboard_theme";
    private static ResourceDictionary? _lightOverlay;

    public static string CurrentTheme { get; private set; } = Dark;

    // 테마가 바뀔 때마다 알림 — 리소스 사전 변경을 자동 반영하지 못하는
    // 코드비하인드(예: AppShell의 선택 메뉴 강조색)를 다시 계산시키기 위함
    public static event Action? ThemeChanged;

    public static void Initialize()
    {
        CurrentTheme = Preferences.Get(PrefKey, Dark);
        Apply(CurrentTheme);
    }

    public static void SetTheme(string theme)
    {
        if (theme != Dark && theme != Light) return;
        if (theme == CurrentTheme) return;

        CurrentTheme = theme;
        Preferences.Set(PrefKey, theme);
        Apply(theme);
        ThemeChanged?.Invoke();
    }

    private static void Apply(string theme)
    {
        var app = Application.Current;
        if (app is null) return;

        var merged = app.Resources.MergedDictionaries;

        if (_lightOverlay is not null && merged.Contains(_lightOverlay))
            merged.Remove(_lightOverlay);

        if (theme == Light)
        {
            _lightOverlay ??= new LightColors();
            merged.Add(_lightOverlay);
        }
    }
}
