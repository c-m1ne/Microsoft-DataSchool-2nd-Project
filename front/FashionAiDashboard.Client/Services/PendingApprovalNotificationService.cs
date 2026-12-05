using FashionAiDashboard.Client.Models;

namespace FashionAiDashboard.Client.Services;

// 협업 허브 화면(CollabHubViewModel)의 20초 폴링/토스트는 그 화면에 "머무는 동안"에만 동작한다
// (OnDisappearing에서 StopPolling). 그런데 Teams 카드(위험재고 재발주 승인 요청)는 홈 화면 등
// 다른 화면을 보고 있을 때도 도착할 수 있으므로, 상단 내비게이션의 "협업 허브" 탭에 항상
// 배지로 대기 건수를 보여주기 위한 앱 전역(화면 이동과 무관한) 폴링 서비스.
//
// CollabHubViewModel의 기존 폴링과는 완전히 별개로 돈다 — 기존 화면 로직은 건드리지 않고
// 순수 추가(additive)로만 붙인다. 로그인 직후 AppShell 생성 시 1회 Start()가 호출되며,
// 이후 앱이 살아있는 동안 계속 돈다(로그아웃해도 별도로 멈추지 않지만, 로그아웃 시 토큰이
// 없어져 TokenProvider가 null을 반환하므로 폴링 자체는 조용히 빈 목록만 받게 된다).
public static class PendingApprovalNotificationService
{
    private static readonly IDataverseReorderService ReorderService = new DataverseReorderApiService();
    private static IDispatcherTimer? _timer;
    private static bool _isPolling;

    public static int PendingCount { get; private set; }

    // TopNavBar가 여러 페이지에서 각각 새 인스턴스로 만들어지므로, 값이 실제로 바뀔 때만
    // 이벤트를 발행해 불필요한 UI 갱신을 줄인다.
    public static event Action<int>? PendingCountChanged;

    public static void Start()
    {
        if (_timer is not null) return;

        // 배지는 데스크톱 상단 탭(TopNavBar, 폰에서는 숨김)에만 있으므로 폰에서는 폴링할 필요가 없다
        // — 20초마다 Dataverse를 부르는 네트워크/배터리 비용만 생긴다.
        if (DeviceInfo.Idiom == DeviceIdiom.Phone) return;

        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null) return;

        _ = PollAsync();

        _timer = dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromSeconds(20);
        _timer.Tick += async (_, _) => await PollAsync();
        _timer.Start();
    }

    private static async Task PollAsync()
    {
        // 이전 호출이 아직 안 끝났는데(Dataverse 왕복이 느릴 때, DataverseReorderApiService 주석 참고
        // — 20초 넘긴 사례 있음) 다음 타이머 틱이 겹쳐 들어오는 걸 막는다.
        if (_isPolling) return;
        _isPolling = true;
        try
        {
            var all = await ReorderService.GetReorderRecommendationsAsync();
            var count = all.Count(r => r.Status == RecommendationStatus.Pending);

            if (count == PendingCount) return;
            PendingCount = count;
            PendingCountChanged?.Invoke(count);
        }
        catch (Exception ex)
        {
            // 타이머 Tick은 async void라 여기서 예외가 새면 앱이 죽는다 — 네트워크/토큰 문제는 다음 틱에 재시도.
            System.Diagnostics.Debug.WriteLine($"[PendingApprovalNotificationService] 폴링 실패: {ex.Message}");
        }
        finally
        {
            _isPolling = false;
        }
    }
}
