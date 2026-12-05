using FashionAiDashboard.Client.Graphics;
using FashionAiDashboard.Client.Helpers;
using FashionAiDashboard.Client.ViewModels;

namespace FashionAiDashboard.Client.Views;

public partial class HomePage : ContentPage
{
    public HomePage()
    {
        InitializeComponent();
        TopNav.SetActiveRoute("home");

        var vm = new HomeViewModel();
        BindingContext = vm;

        HoverEffect.Attach(KpiReturnRateCard);
        HoverEffect.Attach(KpiInventoryTurnCard);
        HoverEffect.Attach(KpiAvgOrderCard);
        HoverEffect.Attach(KpiSalesCard);
        HoverEffect.Attach(SalesTrendCard);
        HoverEffect.Attach(CategoryInventoryCard);
        HoverEffect.Attach(ReturnReasonCard);
        HoverEffect.Attach(SalesPieCard);
        HoverEffect.Attach(StoreMapCard);
        HoverEffect.Attach(ActivityHeatmapCard);

        // 폰: Power BI 로드 전 플레이스홀더 WebView도 스와이프를 가로채지 않게 (ApplyPowerBiVisuals의 폰 처리 참고)
        if (DeviceInfo.Idiom == DeviceIdiom.Phone)
        {
            ArrangePhoneSections();

            // 팀 일정 달력(CollectionView)은 iOS에서 그 자체가 스크롤 뷰(UICollectionView)라, 폰 첫 화면
            // 대부분을 차지하는 이 달력 위에서 세로로 밀면 달력이 바운스만 하고 페이지는 안 내려간다.
            // 높이가 고정(366)이라 내부 스크롤이 필요 없으므로 폰에서는 꺼서 스와이프가 페이지로 가게 한다.
            TeamCalendarDaysView.Loaded += (_, _) => DisableNativeScrolling(TeamCalendarDaysView);

            foreach (var wv in new[] { StoreMapWebView, KpiReturnRateWebView, KpiInventoryTurnWebView, KpiAvgOrderWebView,
                                       KpiSalesWebView, ReturnReasonWebView, SalesPieWebView, SalesTrendWebView, CategoryInventoryWebView })
                wv.InputTransparent = true;
        }

        // HTML이 준비되면 vm이 이 이벤트를 발행 — 그때 각 카드의 WebView를 새로 만들어 교체한다.
        vm.PowerBiVisualsReady += () => ApplyPowerBiVisuals(vm);

        // 캘린더에서 날짜 범위가 바뀌면(적용 버튼 없이, 두 번째 날짜 탭으로 자동 확정) 기간이 바뀐다
        // — 이미 로드된 WebView들에 재임베드 없이 applyDateFilter만 다시 호출한다
        // (최초 로드분은 BuildVisualEmbedHtml이 'loaded' 시점에 자동 적용).
        vm.DateRangeChanged += ApplyDateRangeToVisuals;

        // 헤더의 DashboardRangeCalendar가 범위 선택을 끝내면(두 번째 날짜 탭) 발행 —
        // ViewModel의 RangeStart/RangeEnd는 양방향 바인딩으로 이미 갱신돼 있으므로
        // ApplyDateRangeCommand만 실행해서 위 DateRangeChanged 파이프라인을 그대로 태운다.
        DashboardCalendarControl.RangeApplied += (_, _) => vm.ApplyDateRangeCommand.Execute(null);

        // 구독을 먼저 끝낸 뒤에 로딩을 시작해야 완료 이벤트를 놓치지 않는다.
        _ = vm.LoadPowerBiCommand.ExecuteAsync(null);
    }

    // 폰 전용 섹션 순서 (사용자 지정, 2026-09-28). 맥 레이아웃은 XAML의 여러 Grid(3컬럼 헤더,
    // KPI|반품+매출액 2컬럼 등)에 섹션이 나뉘어 있어서 OnIdiom Grid.Row만으로는 순서를 자유롭게 못 바꾼다.
    // 그래서 폰에서만 각 섹션을 원래 부모에서 떼어내 MainStack 한 줄에 원하는 순서로 다시 쌓는다.
    // 컨테이너(x:Name)는 그대로 옮겨지므로 ApplyPowerBiVisuals/PushDateFilter는 수정 없이 동작한다.
    private void ArrangePhoneSections()
    {
        var heatmapSection = new VerticalStackLayout { Spacing = 14 };
        heatmapSection.Children.Add(new Label { Text = "활동 히트맵", Style = (Style)Application.Current!.Resources["SectionTitleStyle"] });

        var order = new View[]
        {
            GreetingRow,
            PowerBiStatusLabel,
            TeamScheduleSection,        // 1. 팀 일정
            SalesPieSection,            // 2. 매출액 (도넛/파이)
            StoreMapSection,            //    매장 별 매출 지도 (매출액과 캘린더 사이)
            DashboardCalendarControl,   // 3. 대시보드 기간 캘린더
            SalesTrendSection,          // 4. 최근 14일 매출 추이
            CategoryInventorySection,   // 5. 카테고리별 재고 현황
            KpiGrid,                    // 6. KPI 2x2
            ReturnReasonSection,        // 7. 반품 현황
            heatmapSection,             // 8. 활동 히트맵 (매트릭스)
        };

        foreach (var view in order)
            (view.Parent as Layout)?.Remove(view);

        ((Layout?)ActivityHeatmapContainer.Parent)?.Remove(ActivityHeatmapContainer);
        heatmapSection.Children.Add(ActivityHeatmapContainer);

        MainStack.Children.Clear();
        foreach (var view in order)
            MainStack.Children.Add(view);
    }

    private static void DisableNativeScrolling(VisualElement view)
    {
#if IOS
        static void Walk(UIKit.UIView v)
        {
            if (v is UIKit.UIScrollView sv)
            {
                sv.ScrollEnabled = false;
                sv.Bounces = false;
            }
            foreach (var child in v.Subviews)
                Walk(child);
        }
        if (view.Handler?.PlatformView is UIKit.UIView root)
            Walk(root);
#endif
    }

    // table/column을 생략하면 각 비주얼이 임베드될 때 정해둔 기본 기준(orders/order_date, 반품
    // 현황만 return_request/request_date)을 그대로 쓴다.
    private static void PushDateFilter(Grid? container, DateTime start, DateTime end, string? table = null, string? column = null)
    {
        if (container is null || container.Children.Count < 2) return;
        if (container.Children[^1] is not WebView webView) return;

        var startIso = start.ToString("yyyy-MM-dd");
        var endIso = end.ToString("yyyy-MM-dd");
        var tableArg = table is null ? "undefined" : $"'{table}'";
        var columnArg = column is null ? "undefined" : $"'{column}'";

        _ = webView.EvaluateJavaScriptAsync(
            $"window.applyDateFilter && window.applyDateFilter('{startIso}','{endIso}',{tableArg},{columnArg})");
    }

    private void ApplyDateRangeToVisuals(DateTime start, DateTime end)
    {
        PushDateFilter(KpiReturnRateContainer, start, end);
        PushDateFilter(KpiInventoryTurnContainer, start, end);
        PushDateFilter(KpiAvgOrderContainer, start, end);
        PushDateFilter(KpiSalesContainer, start, end);
        PushDateFilter(SalesTrendContainer, start, end);
        PushDateFilter(CategoryInventoryContainer, start, end);
        PushDateFilter(SalesPieContainer, start, end);
        PushDateFilter(ReturnReasonContainer, start, end, "return_request", "request_date");
        PushDateFilter(StoreMapContainer, start, end);

        // 활동 히트맵은 아직 Power BI 비주얼 GUID가 없어서 WebView가 안 들어있는 상태라
        // PushDateFilter 내부에서 조용히 무시된다(container.Children[^1]이 WebView가 아니면 return).
        // GUID 연결 후 ApplyPowerBiVisuals에 Replace(...) 호출만 추가하면 이 줄이 그대로 작동한다.
        PushDateFilter(ActivityHeatmapContainer, start, end);
    }

    private static T GetResource<T>(string key, T fallback)
    {
        if (Application.Current?.Resources.TryGetValue(key, out var value) == true && value is T typed)
            return typed;
        return fallback;
    }

    private void ApplyPowerBiVisuals(HomeViewModel vm)
    {
        // 로컬 HTML을 file://로 직접 로드하지 않고, 앱 안에 띄운 작은 로컬 HTTP 서버
        // (127.0.0.1)로 서빙한다 — WKWebView 입장에서는 평범한 http:// 페이지를 여는 것과
        // 동일해지므로 로컬 파일 로드 특유의 샌드박스/권한 문제를 피할 수 있고, 루프백 접속은
        // App Transport Security 예외 대상이라 별도 설정 없이 항상 허용된다.
        LocalHttpServer.EnsureStarted();

        void Replace(Grid? container, string? html, string label, double heightRequest, double margin)
        {
            if (container is null || string.IsNullOrEmpty(html))
                return;

            string localUrl;
            try
            {
                var fileName = $"pbi_{label}_{DateTime.Now:HHmmssfff}.html";
                var tempPath = Path.Combine(FileSystem.CacheDirectory, fileName);
                File.WriteAllText(tempPath, html);
                localUrl = $"http://127.0.0.1:{LocalHttpServer.Port}/{fileName}";
            }
            catch (Exception)
            {
                return;
            }

            var fresh = new WebView
            {
                Source = new UrlWebViewSource { Url = localUrl },
                BackgroundColor = GetResource("Surface", Colors.Black),
                // 폰: 히트맵 외 차트는 터치를 받지 않게(페이지 스크롤 우선) — 아래 HandlerChanged의 네이티브 처리와 같은 목적
                InputTransparent = DeviceInfo.Idiom == DeviceIdiom.Phone && label != "ActivityHeatmap",
                HeightRequest = heightRequest,
                Margin = new Thickness(margin)
            };

            fresh.HandlerChanged += (_, _) =>
            {
#if MACCATALYST || IOS
                // WKWebView 자체 모서리를 둥글리는 건 Apple 플랫폼 전용 API라 여기서만 적용한다.
                // Windows(WebView2)는 자체 모서리 API가 없어 생략 — 필요하면 카드 Border 쪽
                // 클리핑으로 대체 가능하지만 시각적 차이는 미미하다.
                if (fresh.Handler?.PlatformView is WebKit.WKWebView native)
                {
                    native.Layer.CornerRadius = 16f;
                    native.Layer.MasksToBounds = true;

#if IOS
                    // 폰: 홈은 화면 대부분이 Power BI WebView라, 손가락이 차트 위에 있으면 세로 스와이프를
                    // WKWebView 자체 스크롤/Power BI 터치 핸들러가 가져가서 페이지(ScrollView)가 안 움직인다.
                    // 폰에서는 차트를 보기 전용으로 두고 터치를 받지 않게 해서 스와이프가 항상 페이지 스크롤로 가게 한다.
                    // 예외: 활동 히트맵(매트릭스)은 시간 컬럼이 많아 폰 폭에 다 안 들어가므로, 매트릭스 안에서
                    // 가로로 밀어 볼 수 있게 터치를 살려둔다.
                    if (DeviceInfo.Idiom == DeviceIdiom.Phone)
                    {
                        // 모든 WebView 공통: WKWebView 자체 스크롤 뷰의 PanGestureRecognizer를 꺼서, WebView 위에서
                        // 세로로 밀어도 이 제스처가 먼저 잡아 부모 ScrollView(페이지) 스크롤을 막지 않게 한다.
                        // (Power BI 비주얼은 WebView 크기에 딱 맞게 그려져서 WebView 자체 스크롤은 원래 필요 없음.
                        //  매트릭스 가로 스크롤은 Power BI가 iframe 안에서 JS로 처리하므로 이걸 꺼도 동작한다.)
                        native.ScrollView.ScrollEnabled = false;
                        native.ScrollView.Bounces = false;
                        native.ScrollView.PanGestureRecognizer.Enabled = false;

                        if (label != "ActivityHeatmap")
                            native.UserInteractionEnabled = false;
                    }
#endif
                }
#endif
            };

            // 기존에 들어있던 WebView(들)를 제거하고 새 WebView를 같은 Grid 셀에 얹는다.
            for (int i = container.Children.Count - 1; i >= 1; i--)
            {
                container.Children.RemoveAt(i);
            }
            container.Children.Add(fresh);
        }

        // 주의(2026-09-29): 각 Replace() 호출의 4번째 인자(heightRequest)가 실제로 화면에
        // 보이는 WebView 크기를 결정한다. HomePage.xaml에 있는 WebView의 HeightRequest는
        // 여기서 새 WebView로 완전히 교체되기 전까지만 잠깐 보이는 플레이스홀더용이라, XAML
        // 쪽 숫자만 고쳐서는 실제 렌더링 크기가 바뀌지 않는다 — 크기를 조정하려면 반드시
        // 이 아래 Replace(...) 호출들의 숫자를 고쳐야 한다.
        //
        // 폰(아이폰 세로 단일 컬럼 레이아웃)은 두 번째 값(phone)을 쓴다 — HomePage.xaml의
        // {OnIdiom ... Phone=...} 값과 항상 같이 맞출 것. MacCatalyst(Idiom=Tablet)는 첫 번째 값 그대로.
        var isPhone = DeviceInfo.Idiom == DeviceIdiom.Phone;
        double H(double desktop, double phone) => isPhone ? phone : desktop;

        Replace(KpiReturnRateContainer, vm.KpiReturnRateHtml, "KpiReturnRate", 160, H(21, 14));
        Replace(KpiInventoryTurnContainer, vm.KpiInventoryTurnHtml, "KpiInventoryTurn", 160, H(21, 14));
        Replace(KpiAvgOrderContainer, vm.KpiAvgOrderHtml, "KpiAvgOrder", 160, H(21, 14));
        Replace(KpiSalesContainer, vm.KpiSalesHtml, "KpiSales", 160, H(21, 14));

        Replace(SalesTrendContainer, vm.SalesTrendHtml, "SalesTrendChart", H(420, 300), 5);
        Replace(CategoryInventoryContainer, vm.CategoryInventoryHtml, "CategoryInventoryChart", H(440, 360), 5);

        Replace(ReturnReasonContainer, vm.ReturnReasonHtml, "ReturnReasonChart", H(340, 320), 5);
        Replace(SalesPieContainer, vm.SalesPieHtml, "SalesPieChart", H(340, 320), 5);
        Replace(StoreMapContainer, vm.StoreMapHtml, "StoreMapChart", H(420, 360), 5);
        Replace(ActivityHeatmapContainer, vm.ActivityHeatmapHtml, "ActivityHeatmap", H(420, 300), 5);
    }
}
