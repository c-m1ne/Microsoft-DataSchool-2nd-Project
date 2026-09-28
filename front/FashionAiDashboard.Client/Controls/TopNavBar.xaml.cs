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
    private Dictionary<Border, Label> _labels = new();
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

        // 탭 5개 라벨 — SetSelected()에서 선택된 탭만 강조색으로, 나머지는 다시 무채색으로 되돌린다.
        _labels = new Dictionary<Border, Label>
        {
            [NavHome] = NavHomeLabel,
            [NavCollab] = NavCollabLabel,
            [NavApproval] = NavApprovalLabel,
            [NavForecast] = NavForecastLabel,
            [NavLookup] = NavLookupLabel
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

        WirePhoneHeader();

        // 설정 팝업에서 테마를 바꾸면 리소스 사전은 즉시 갱신되지만,
        // 선택된 탭의 강조색은 코드비하인드에서 계산해 둔 값이라 직접 다시 계산해 줘야 함
        ThemeService.ThemeChanged += OnThemeChanged;

        // 협업 허브 탭 배지 — 이 TopNavBar 인스턴스가 살아있는 동안(현재 페이지가 보이는 동안)
        // 전역 폴링 서비스의 최신 값을 즉시 반영하고, 값이 바뀔 때마다 갱신한다. 페이지가
        // 사라지면(Unloaded) 반드시 구독을 해제해야 한다 — static 이벤트라 안 끊으면 예전
        // 페이지의 TopNavBar 인스턴스가 계속 메모리에 남아있게 된다.
        // Shell 탭 페이지는 다른 탭으로 가면 Unloaded, 돌아오면 다시 Loaded된다 — 생성자에서 한 번만
        // 구독하면 한 번 떠났다 돌아온 뒤로는 배지가 더 이상 갱신되지 않으므로 Loaded/Unloaded에 맞춰 짝을 맞춘다.
        Loaded += (_, _) =>
        {
            UpdateCollabBadge(PendingApprovalNotificationService.PendingCount);
            PendingApprovalNotificationService.PendingCountChanged -= OnPendingApprovalCountChanged;
            PendingApprovalNotificationService.PendingCountChanged += OnPendingApprovalCountChanged;
        };
        Unloaded += (_, _) => PendingApprovalNotificationService.PendingCountChanged -= OnPendingApprovalCountChanged;
    }

    private void OnPendingApprovalCountChanged(int count) =>
        MainThread.BeginInvokeOnMainThread(() => UpdateCollabBadge(count));

    private void UpdateCollabBadge(int count)
    {
        NavCollabBadge.IsVisible = count > 0;
        NavCollabBadgeLabel.Text = count > 99 ? "99+" : count.ToString();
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

    // 폰 전용 컴팩트 헤더(PhoneHeader) 버튼 연결 — 동작은 데스크톱 바의 로그조회/설정/로그아웃과 동일.
    // 폰에서는 로그아웃 버튼을 따로 두지 않고, 프로필 원(이니셜)을 탭하면 액션시트로 확인받는다.
    private void WirePhoneHeader()
    {
        var logTap = new TapGestureRecognizer();
        logTap.Tapped += async (s, e) =>
        {
            var label = RouteScreenLabels.TryGetValue(_activeRoute, out var l) ? l : null;
            await Shell.Current!.Navigation.PushModalAsync(new ApiLogPopupPage(label));
        };
        PhoneLogButton.GestureRecognizers.Add(logTap);

        var settingsTap = new TapGestureRecognizer();
        settingsTap.Tapped += async (s, e) => await Shell.Current!.Navigation.PushModalAsync(new SettingsPage());
        PhoneSettingsButton.GestureRecognizers.Add(settingsTap);

        var profileTap = new TapGestureRecognizer();
        profileTap.Tapped += async (s, e) =>
        {
            var user = CurrentUserService.Current;
            var title = user is null ? "계정" : $"{ProfileIdLabel.Text} · {user.Title}";
            var choice = await Shell.Current!.DisplayActionSheet(title, "취소", "로그아웃");
            if (choice == "로그아웃")
                OnLogoutTapped(s, e);
        };
        PhoneProfileButton.GestureRecognizers.Add(profileTap);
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
        PhoneProfileInitialLabel.Text = string.IsNullOrWhiteSpace(user.Initial) ? "?" : user.Initial;
        ToolTipProperties.SetText(LogoutButton, $"{ProfileIdLabel.Text} · {user.Title} (로그아웃)");
    }

    private async void OnLogoutTapped(object? sender, TappedEventArgs e)
    {
        CurrentUserService.Current = null;

        // 앱 안의 사용자 정보만 지우면 MSAL 토큰 캐시(키체인)가 남아서, 다음에 로그인 버튼을 누르면
        // 로그인 창 없이 바로 홈으로 들어갔다(2026-09-28). 캐시된 계정/토큰까지 실제로 삭제한다.
        try
        {
            await MsalClientProvider.SignOutAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Logout] MSAL 캐시 삭제 실패: {ex.Message}");
        }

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
        var mutedColor = GetResource("TextMuted", Colors.Gray);
        var buttonIdleColor = Colors.Transparent;

        if (_selectedBorder is not null)
        {
            _selectedBorder.BackgroundColor = buttonIdleColor;
            _selectedBorder.Shadow = null;
            if (_labels.TryGetValue(_selectedBorder, out var prevLabel))
                prevLabel.TextColor = mutedColor;
        }

        border.BackgroundColor = surfaceColor;
        border.Shadow = new Shadow
        {
            Brush = new SolidColorBrush(accentColor),
            Opacity = 0.35f,
            Radius = 16,
            Offset = new Point(0, -4)
        };
        if (_labels.TryGetValue(border, out var newLabel))
            newLabel.TextColor = accentColor;

        // 탭 전환이 눈에 덜 뚝뚝 끊겨 보이도록 살짝 페이드 인 — FadeTo(0→1)는 InputTransparent라
        // 클릭 반응성에는 영향 없다.
        border.Opacity = 0.4;
        _ = border.FadeTo(1, 120, Easing.CubicOut);

        foreach (var b in _routes.Keys)
        {
            if (b != border)
            {
                if (b.BackgroundColor != buttonIdleColor)
                    b.BackgroundColor = buttonIdleColor;
                if (_labels.TryGetValue(b, out var otherLabel) && otherLabel.TextColor != mutedColor)
                    otherLabel.TextColor = mutedColor;
            }
        }

        _selectedBorder = border;
    }
}
