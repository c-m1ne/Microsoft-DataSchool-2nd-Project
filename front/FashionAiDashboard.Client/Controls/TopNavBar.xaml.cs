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

        // 설정 팝업에서 테마를 바꾸면 리소스 사전은 즉시 갱신되지만,
        // 선택된 탭의 강조색은 코드비하인드에서 계산해 둔 값이라 직접 다시 계산해 줘야 함
        ThemeService.ThemeChanged += OnThemeChanged;
    }

    // 각 페이지가 자신의 라우트 이름으로 현재 탭을 활성 표시하도록 호출한다.
    // 예: HomePage 생성자에서 TopNav.SetActiveRoute("home");
    public void SetActiveRoute(string route)
    {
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
        SetSelected(border);

        // Shell 기본 전환 애니메이션 대신 가벼운 페이드로 직접 제어한다.
        // 목적지 페이지는 Shell이 처음 방문 이후로 캐시해서 재사용하므로(재생성 아님),
        // 체감 속도의 대부분은 이 전환 애니메이션 자체의 길이가 좌우한다.
        var currentPage = Shell.Current?.CurrentPage;
        if (currentPage is not null)
            await currentPage.FadeTo(0, 45, Easing.CubicIn);

        await Shell.Current!.GoToAsync($"//{route}", animate: false);

        var newPage = Shell.Current?.CurrentPage;
        if (newPage is not null)
        {
            newPage.Opacity = 0;
            await newPage.FadeTo(1, 110, Easing.CubicOut);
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
