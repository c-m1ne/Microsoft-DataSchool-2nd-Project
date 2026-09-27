using FashionAiDashboard.Client.ViewModels;

namespace FashionAiDashboard.Client.Views;

public partial class CollabHubPage : ContentPage
{
    public CollabHubPage()
    {
        InitializeComponent();
        TopNav.SetActiveRoute("collabhub");
        BindingContext = new CollabHubViewModel();
    }

    // 신규 발주 폴링 타이머는 이 화면에 있을 때만 돌아야 한다 — 안 멈추면 다른 탭으로
    // 이동해도 백그라운드에서 계속 돌며 방문할 때마다 타이머가 하나씩 더 쌓인다.
    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (BindingContext is CollabHubViewModel vm)
            vm.StopPolling();
    }
}
