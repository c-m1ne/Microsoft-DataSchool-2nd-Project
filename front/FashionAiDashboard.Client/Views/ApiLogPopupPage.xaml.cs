using System.Collections.ObjectModel;
using FashionAiDashboard.Client.Services;

namespace FashionAiDashboard.Client.Views;

// "로그조회" 팝업 — 현재 화면(screenLabel)이 부른 API만 걸러서 보여준다.
// screenLabel이 null이면(홈 등, 아직 로그를 남기지 않는 화면) 전체 로그를 보여준다.
public partial class ApiLogPopupPage : ContentPage
{
    private readonly string? _screenLabel;

    public ApiLogPopupPage(string? screenLabel)
    {
        InitializeComponent();
        _screenLabel = screenLabel;

        TitleLabel.Text = screenLabel is null ? "API 호출 로그 (전체)" : $"API 호출 로그 · {screenLabel}";

        Refresh();
        ApiCallLogService.Entries.CollectionChanged += OnEntriesChanged;
    }

    private void OnEntriesChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        => MainThread.BeginInvokeOnMainThread(Refresh);

    private void Refresh()
    {
        var source = _screenLabel is null
            ? ApiCallLogService.Entries
            : new ObservableCollection<ApiLogEntry>(ApiCallLogService.Entries.Where(x => x.Screen == _screenLabel));

        LogList.ItemsSource = source;
    }

    private async void OnCloseClicked(object? sender, EventArgs e)
    {
        ApiCallLogService.Entries.CollectionChanged -= OnEntriesChanged;
        await Navigation.PopModalAsync();
    }
}
