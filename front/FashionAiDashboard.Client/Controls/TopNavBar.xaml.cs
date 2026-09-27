using FashionAiDashboard.Client.Services;
using FashionAiDashboard.Client.Views;

namespace FashionAiDashboard.Client.Controls;

// 좌측 사이드바(AppShell.FlyoutContent)를 대체하는 상단 내비게이션 바.
// Shell.TitleView로는 MacCatalyst에서 높이가 시스템 내비게이션 바에 눌려 원하는
// 크기가 안 나와서, 각 페이지가 자기 콘텐츠 맨 위에 이 컨트롤을 직접 얹는 방식으로
// 바꿨다 (HomePage/CollabHubPage/ApprovalHistoryPage/ForecastComparePage/DataLookupPage).
public partial class TopNavBar : ContentView
{
    private Border? _selectedBorder;
    private Dictionary<Border, string> _routes = new();
    private string _activeRoute = "home";
    private bool _isNavigating;

    // "로그조회" 팝업이 화면별로 걸러 보여줄 때 쓰는 라우트→화면 이름 매핑.
    // 아직 API 로그를 남기지 않는 화면(홈/협업 허브/승인이력)은 null로 두면 팝업이 전체를 보여준다.
    private static readonly Dictionary<string, string?> RouteScreenLabels = new()
    {
        ["home"] = null,
        ["collabhub"] = null,
        ["approvalhistory"] = null,
        ["forecastcompare"] = "예측대조",
        ["datalookup"] = "데이터 조회"
    };

    public TopNavBar()
    {
        InitializeComponent();

        _routes = new Dictionary<Border, string>
        {
            [NavHome] = "home",
            [NavCollab] = "collabhub",
            [NavApproval] = "approvalhistory",
            [NavForecast] = "forecastcompare",
            [NavLookup] = "datalookup"
        };

        foreach (var pair in _routes)
        {
            var border = pair.Key;
            var route = pair.Value;
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (s, e) => await NavigateTo(border, route);
            border.GestureRecognizers.Add(tap);
        }

        SetSelected(NavHome);
        LoadCurrentUser();

        var logoutTap = new TapGestureRecognizer();
        logoutTap.Tapped += OnLogoutTapped;
        LogoutButton.GestureRecognizers.Add(logoutTap);

        var settingsTap = new TapGestureRecognizer();
        settingsTap.Tapped += async (s, e) => await Shell.Current!.Navigation.PushModalAsync(new SettingsPage());
        SettingsButton.GestureRecognizers.Add(settingsTap);
        ToolTipProperties.SetText(SettingsButton, "설정");

        var logTap = new TapGestureRecognizer();
        logTap.Tapped += async (s, e) =>
        {
            var label = RouteScreenLabels.TryGetValue(_activeRoute, out var l) ? l : null;
            await Shell.Current!.Navigation.PushModalAsync(new ApiLogPopupPage(label));
        };
        LogButton.GestureRecognizers.Add(logTap);
        ToolTipProperties.SetText(LogButton, "이 화면이 호출한 API 로그 보기");

        // 설정 팝업에서 테마를 바꾸면 리소스 사전은 즉시 갱신되지만,
        // 선택된 탭의 강조색은 코드비하인드에서 계산해 둔 값이라 직접 다시 계산해 줘야 함
        ThemeService.ThemeChanged += OnThemeChanged;
    }

    // 각 페이지가 자신의 라우트 이름으로 현재 탭을 활성 표시하도록 호출한다.
    // 예: HomePage 생성자에서 TopNav.SetActiveRoute("home");
    public void SetActiveRoute(string route)
    {
        _activeRoute = route;
        var match = _routes.FirstOrDefault(p => p.Value == route);
        if (match.Key is not null)
            SetSelected(match.Key);
    }

    private void OnThemeChanged()
    {
        if (_selectedBorder is null) return;
        MainThread.BeginInvokeOnMainThread(() => SetSelected(_selectedBorder));
    }

    private void LoadCurrentUser()
    {
        var user = CurrentUserService.Current;
        if (user is null) return;

        ProfileIdLabel.Text = string.IsNullOrWhiteSpace(user.DisplayName) ? user.Username : user.DisplayName;
        ProfileTitleLabel.Text = user.Title;
        ToolTipProperties.SetText(LogoutButton, $"{ProfileIdLabel.Text} · {user.Title} (로그아웃)");
    }

    private void OnLogoutTapped(object? sender, TappedEventArgs e)
    {
        CurrentUserService.Current = null;

        if (Application.Current?.Windows.Count > 0)
        {
            Application.Current.Windows[0].Page = new AuthFlowPage();
        }
    }

    private static T GetResource<T>(string key, T fallback)
    {
        if (Application.Current?.Resources.TryGetValue(key, out var value) == true && value is T typed)
            return typed;
        return fallback;
    }

    private async Task NavigateTo(Border border, string route)
    {
        // 탭을 연달아 빠르게 누르면 이전 NavigateTo가 아직 fade/네비게이션 중일 때 새
        // 호출이 겹쳐 들어와서, 실제로는 A 화면인데 상단 탭은 B가 눌린 것처럼 보이는
        // 불일치가 간헐적으로 발생했다 — 진행 중인 전환은 무시하고 새 탭만 반영한다.
        if (_isNavigating) return;
        _isNavigating = true;

        try
        {
            // 2026-09-27: 예전엔 GoToAsync를 시작하기도 전에 SetSelected/activeRoute를 먼저
            // 반영했다(네비게이션 대기 없이 탭이 즉시 눌리는 것처럼 보이게 하려는 의도였음).
            // 근데 모달(설정/API 로그 팝업)이 떠 있는 상태 등에서 GoToAsync가 실제로는 화면을
            // 못 바꾸는 경우에도 탭 강조만 먼저 바뀌어버려서, "탭은 A인데 화면은 B" 식으로
            // 어긋나는 문제가 있었다. 그래서 이제 실제 네비게이션이 성공한 뒤에만 탭을 반영한다.
            await Shell.Current!.GoToAsync($"//{route}", animate: false);

            SetSelected(border);
            _activeRoute = route;

            var newPage = Shell.Current?.CurrentPage;
            if (newPage is not null)
            {
                newPage.Opacity = 0;
                await newPage.FadeTo(1, 80, Easing.CubicOut);
            }
        }
        finally
        {
            _isNavigating = false;
        }
    }

    private void SetSelected(Border border)
    {
        var surfaceColor = GetResource("Surface", Colors.Black);
        var accentColor = GetResource("Accent", Colors.HotPink);
        var buttonIdleColor = Colors.Transparent;

        if (_selectedBorder is not null)
        {
            _selectedBorder.BackgroundColor = buttonIdleColor;
            _selectedBorder.Shadow = null;
        }

        border.BackgroundColor = surfaceColor;
        border.Shadow = new Shadow
        {
            Brush = new SolidColorBrush(accentColor),
            Opacity = 0.35f,
            Radius = 16,
            Offset = new Point(0, -4)
        };

        foreach (var b in _routes.Keys)
        {
            if (b != border && b.BackgroundColor != buttonIdleColor)
                b.BackgroundColor = buttonIdleColor;
        }

        _selectedBorder = border;
    }
}
