using FashionAiDashboard.Client.Graphics;
using FashionAiDashboard.Client.ViewModels;

namespace FashionAiDashboard.Client.Views;

public partial class DataLookupPage : ContentPage
{
    private readonly DataLookupViewModel _vm;
    private readonly LabeledBarChartDrawable _barDrawable = new();

    public DataLookupPage()
    {
        InitializeComponent();
        TopNav.SetActiveRoute("datalookup");

        _vm = new DataLookupViewModel();
        BindingContext = _vm;

        ResultBarChartView.Drawable = _barDrawable;
        _vm.ResultsUpdated += OnResultsUpdated;
        OnResultsUpdated();

        _vm.ChatMessageAdded += OnChatMessageAdded;
    }

    private void OnResultsUpdated()
    {
        _barDrawable.Bars = _vm.ResultBars;
        ResultBarChartView.Invalidate();

        // "그래프 안보이는 현상" 수정: ResultBarChartView는 IsVisible="{Binding HasResults}"라
        // 숨김→표시로 바뀌는 시점과 겹치면, 레이아웃이 새 크기로 자리잡기 전에 그려져서
        // 빈 화면으로 남는 경우가 있었다. 레이아웃 패스가 끝난 뒤 한 번 더 무효화해 보정한다.
        if (_vm.HasResults)
        {
            Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(80), () =>
            {
                if (ResultBarChartView.IsVisible)
                    ResultBarChartView.Invalidate();
            });
        }
    }

    private async void OnChatMessageAdded()
    {
        // 새 메시지가 추가되면 채팅 패널을 맨 아래로 스크롤한다.
        await Task.Delay(50);
        if (ChatList.Height > 0)
            await ChatScroll.ScrollToAsync(ChatList, ScrollToPosition.End, true);
    }

    // ===== 이용 가이드 팝업 (화면을 꽉 채우지 않고 카드만 중앙에 노출) =====
    private void OnGuideOpenClicked(object? sender, EventArgs e) => GuideOverlay.IsVisible = true;
    private void OnGuideCloseClicked(object? sender, EventArgs e) => GuideOverlay.IsVisible = false;
    private void OnGuideOverlayBackgroundTapped(object? sender, TappedEventArgs e) => GuideOverlay.IsVisible = false;

    // 카드 내부를 눌렀을 때는 배경 탭 핸들러로 이벤트가 전달되지 않도록 여기서 소비만 한다.
    private void OnGuideCardTapped(object? sender, TappedEventArgs e) { }

    // 아코디언: 섹션 헤더를 누르면 해당 섹션만 펼치고/접는다(다른 섹션과는 독립적).
    private void OnGuideSection1HeaderTapped(object? sender, TappedEventArgs e)
        => ToggleGuideSection(GuideSection1Content, GuideSection1Chevron);

    private void OnGuideSection2HeaderTapped(object? sender, TappedEventArgs e)
        => ToggleGuideSection(GuideSection2Content, GuideSection2Chevron);

    private static void ToggleGuideSection(VerticalStackLayout content, Label chevron)
    {
        content.IsVisible = !content.IsVisible;
        chevron.Text = content.IsVisible ? "▲" : "▼";
    }
}
