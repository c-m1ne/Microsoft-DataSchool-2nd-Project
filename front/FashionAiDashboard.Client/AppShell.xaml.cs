namespace FashionAiDashboard.Client;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        // 협업 허브 탭 배지(위험재고 재발주 승인 Teams 카드 대기 건수)용 앱 전역 폴링 시작 —
        // 로그인 성공 후 AppShell이 만들어질 때 1회만 시작되고, 화면 전환과 무관하게 계속 돈다.
        Services.PendingApprovalNotificationService.Start();

        // 폰(아이폰)에서는 상단 폴더탭(TopNavBar)이 세로 화면에 안 들어가므로, 같은 5개 라우트를
        // 네이티브 하단 탭바(TabBar)로 다시 등록한다. 라우트 이름(home, collabhub...)은 그대로라
        // GoToAsync("//home") 등 기존 네비게이션 코드도 그대로 동작한다.
        // MacCatalyst는 Idiom이 Tablet(UIDeviceFamily=2)이라 이 분기를 타지 않는다 — 기존 AppShell.xaml 그대로.
        if (DeviceInfo.Idiom == DeviceIdiom.Phone)
            UsePhoneTabBar();
    }

    private void UsePhoneTabBar()
    {
        var tabs = new (string Title, string Route, string Icon, Type Page)[]
        {
            ("홈", "home", "nav_home.png", typeof(Views.HomePage)),
            ("협업 허브", "collabhub", "nav_collab.png", typeof(Views.CollabHubPage)),
            ("승인이력", "approvalhistory", "nav_approval.png", typeof(Views.ApprovalHistoryPage)),
            ("예측대조", "forecastcompare", "nav_forecast.png", typeof(Views.ForecastComparePage)),
            ("데이터 조회", "datalookup", "nav_lookup.png", typeof(Views.DataLookupPage)),
        };

        var tabBar = new TabBar();
        foreach (var t in tabs)
        {
            tabBar.Items.Add(new Tab
            {
                Title = t.Title,
                Icon = t.Icon,
                Items = { new ShellContent { Route = t.Route, ContentTemplate = new DataTemplate(t.Page) } }
            });
        }

        Items.Clear();
        Items.Add(tabBar);

        ApplyTabBarColors();
        // 설정에서 테마를 바꾸면 탭바 색도 다시 맞춘다 (TopNavBar.OnThemeChanged와 같은 이유).
        Services.ThemeService.ThemeChanged += () => MainThread.BeginInvokeOnMainThread(ApplyTabBarColors);
    }

    private void ApplyTabBarColors()
    {
        var res = Application.Current!.Resources;
        Shell.SetTabBarBackgroundColor(this, (Color)res["SidebarBg"]);
        Shell.SetTabBarForegroundColor(this, (Color)res["Accent"]);
        Shell.SetTabBarTitleColor(this, (Color)res["Accent"]);
        Shell.SetTabBarUnselectedColor(this, (Color)res["TextMuted"]);
    }
}
