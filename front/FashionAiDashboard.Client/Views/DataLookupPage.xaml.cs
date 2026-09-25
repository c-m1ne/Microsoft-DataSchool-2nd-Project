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
    }

    private async void OnChatMessageAdded()
    {
        // 새 메시지가 추가되면 채팅 패널을 맨 아래로 스크롤한다.
        await Task.Delay(50);
        if (ChatList.Height > 0)
            await ChatScroll.ScrollToAsync(ChatList, ScrollToPosition.End, true);
    }
}
