using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Controls;
using FashionAiDashboard.Client.Models;
using FashionAiDashboard.Client.Services;

namespace FashionAiDashboard.Client.ViewModels;

public partial class HomeViewModel : ObservableObject
{
    public ObservableCollection<KpiCardItem> KpiCards { get; }
    public List<double> SalesTrendValues { get; }
    public List<(string Label, double Value)> CategoryInventoryBars { get; }

    [ObservableProperty] private string currentMonthText = "";
    [ObservableProperty] private string greetingText = "안녕하세요";
    public ObservableCollection<CalendarDayCell> CalendarDays { get; } = new();

    [ObservableProperty] private DateTime? selectedDate;
    [ObservableProperty] private bool isDayPopupOpen;
    [ObservableProperty] private bool isAddFormOpen;
    public ObservableCollection<CalendarEvent> SelectedDateEvents { get; } = new();

    // 일정 추가 폼의 "작성자" — 목업이 아니라 실제로 로그인해서 역할이 확인된 계정만 나온다
    // (아직은 5dt041 하나뿐이라도, 새 계정이 로그인하면 자동으로 늘어남).
    public ObservableCollection<RegisteredUser> AuthorOptions { get; } = new();
    private readonly UserDirectoryApiService _userDirectory = new();

    // 홈 화면에서 Power BI(041 계정 · v3 리포트)를 개별 비주얼로 임베드하는 서비스.
    private readonly PowerBiApiService _powerBi = new();

    public List<string> TaskTypeOptions { get; } = new()
    {
        "발주요청", "초도발주", "가격변경", "프로모션기획",
        "CS이슈처리", "재고이관", "샘플수정요청", "반품정책예외승인"
    };
    public List<string> HourOptions { get; } = Enumerable.Range(9, 13).Select(h => $"{h:00}:00").ToList();

    [ObservableProperty] private RegisteredUser? selectedAuthor;
    [ObservableProperty] private string selectedTaskType = "";
    [ObservableProperty] private string selectedStartHour = "";
    [ObservableProperty] private string selectedEndHour = "";
    [ObservableProperty] private string eventTitle = "";
    [ObservableProperty] private string detailText = "";
    [ObservableProperty] private string formErrorText = "";

    // KPI 카드 4개(반품율/재고회전율/평균주문금액/이번 달 매출) + 차트 5개(매출추이/카테고리별 재고/
    // 반품 현황/매출액/매장별 매출)를 각자 자리에서 개별 비주얼 임베드로 보여주기 위한 원본 HTML 문자열.
    // 여기서는 HTML 문자열만 만들어서 들고 있고, 실제 WebView 생성/교체는 HomePage가
    // PowerBiVisualsReady 이벤트를 받아서 처리한다 (Views/HomePage.xaml.cs 참고).
    // 재구매율은 v3 리디자인에서 제외됨. 전환율(CVR)은 데이터 모델에 방문/세션 데이터가 없어
    // Power BI로 연동할 수 없으므로 대시보드에서 제외한다.
    [ObservableProperty] private string? kpiSalesHtml;
    [ObservableProperty] private string? kpiReturnRateHtml;
    [ObservableProperty] private string? kpiInventoryTurnHtml;
    [ObservableProperty] private string? kpiAvgOrderHtml;
    [ObservableProperty] private string? salesTrendHtml;
    [ObservableProperty] private string? categoryInventoryHtml;
    [ObservableProperty] private string? salesPieHtml;
    [ObservableProperty] private string? returnReasonHtml;
    [ObservableProperty] private string? storeMapHtml;
    [ObservableProperty] private string? activityHeatmapHtml;
    [ObservableProperty] private bool isPowerBiLoading = true;
    [ObservableProperty] private string powerBiStatusText = "Power BI 리포트를 불러오는 중...";
    // 로딩 성공/실패와 무관하게 "보여줄 상태 메시지가 있는지"만 따로 관리한다.
    [ObservableProperty] private bool powerBiStatusVisible = true;

    // 모든 Power BI 비주얼에 공통으로 적용되는 조회 기간(최근 14일 매출 추이 옆 캘린더).
    // 기본값은 "오늘 포함 최근 14일". 반품 사유 분포 차트만 request_date 기준으로 별도 처리한다.
    [ObservableProperty] private DateTime rangeStart = DateTime.Today.AddDays(-13);
    [ObservableProperty] private DateTime rangeEnd = DateTime.Today;

    // 기간이 바뀔 때(캘린더 "적용" 버튼) 발행된다 — HomePage가 이미 로드된 WebView들에
    // EvaluateJavaScriptAsync로 applyDateFilter를 다시 호출해서, 재임베드 없이 필터만 바꾼다.
    public event Action<DateTime, DateTime>? DateRangeChanged;

    [RelayCommand]
    private void ApplyDateRange()
    {
        if (RangeEnd < RangeStart)
            (RangeStart, RangeEnd) = (RangeEnd, RangeStart);

        DateRangeChanged?.Invoke(RangeStart, RangeEnd);
    }

    // HTML이 전부 준비되고 MainThread에서 세팅까지 끝난 직후 발행된다.
    // HomePage가 이걸 받아서 각 WebView에 실제로 강제 로드를 건다.
    public event Action? PowerBiVisualsReady;

    private DateTime _displayedMonth = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private List<CalendarEvent> _allEvents = new();

    public HomeViewModel()
    {
        var displayName = CurrentUserService.Current?.DisplayName;
        GreetingText = string.IsNullOrWhiteSpace(displayName) ? "안녕하세요" : $"안녕하세요, {displayName} 님";

        KpiCards = new ObservableCollection<KpiCardItem>(MockDataService.GetKpiCards());
        SalesTrendValues = MockDataService.GetSalesTrend().Select(p => (double)p.Revenue).ToList();
        CategoryInventoryBars = MockDataService.GetCategoryInventory()
            .Select(c => (c.CategoryCode, (double)c.Quantity))
            .ToList();

        BuildCalendarDays();
        _ = LoadCalendarAsync();
        _ = LoadAuthorOptionsAsync();

        // [핵심 수정] 여기서 바로 실행하지 않는다 — HomePage가 PowerBiVisualsReady 구독을
        // 끝낸 뒤에 LoadPowerBiCommand를 실행해줘야 완료 이벤트를 놓치지 않는다.
    }

    private async Task LoadAuthorOptionsAsync()
    {
        var users = await _userDirectory.GetRegisteredUsersAsync();

        if (users.Count == 0 && CurrentUserService.Current is not null)
        {
            users.Add(new RegisteredUser
            {
                ObjectId = CurrentUserService.Current.ObjectId,
                DisplayName = CurrentUserService.Current.DisplayName,
                Role = CurrentUserService.Current.Role.ToString()
            });
        }

        AuthorOptions.Clear();
        foreach (var u in users)
            AuthorOptions.Add(u);
    }

    [RelayCommand]
    private async Task LoadPowerBiAsync()
    {
        IsPowerBiLoading = true;
        PowerBiStatusVisible = true;
        PowerBiStatusText = "Power BI 리포트를 불러오는 중...";

        try
        {
            var info = await _powerBi.GetHomeEmbedInfoAsync();

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                string Build(string visualName, bool isCard, string table = "orders", string column = "order_date") =>
                    PowerBiApiService.BuildVisualEmbedHtml(info, visualName, isCard, table, column, RangeStart, RangeEnd);

                KpiSalesHtml = Build(PowerBiApiService.HomeReportVisuals.SalesCard, isCard: true);
                KpiReturnRateHtml = Build(PowerBiApiService.HomeReportVisuals.ReturnRateCard, isCard: true);
                KpiInventoryTurnHtml = Build(PowerBiApiService.HomeReportVisuals.InventoryTurnCard, isCard: true);
                KpiAvgOrderHtml = Build(PowerBiApiService.HomeReportVisuals.AvgOrderCard, isCard: true);
                SalesTrendHtml = Build(PowerBiApiService.HomeReportVisuals.SalesTrendChart, isCard: false);
                CategoryInventoryHtml = Build(PowerBiApiService.HomeReportVisuals.CategoryInventoryChart, isCard: false);
                SalesPieHtml = Build(PowerBiApiService.HomeReportVisuals.SalesPieChart, isCard: false);
                ReturnReasonHtml = Build(PowerBiApiService.HomeReportVisuals.ReturnReasonChart, isCard: false, table: "return_request", column: "request_date");
                StoreMapHtml = Build(PowerBiApiService.HomeReportVisuals.StoreMapChart, isCard: false);
                ActivityHeatmapHtml = Build(PowerBiApiService.HomeReportVisuals.ActivityHeatmap, isCard: false);

                PowerBiStatusVisible = false;

                PowerBiVisualsReady?.Invoke();
            });
        }
        catch (Exception ex)
        {
            var message = $"Power BI 로딩 중 오류: {ex.GetType().Name} - {ex.Message}";
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                PowerBiStatusText = message;
                PowerBiStatusVisible = true;
            });
        }
        finally
        {
            await MainThread.InvokeOnMainThreadAsync(() => IsPowerBiLoading = false);
        }
    }

    private async Task LoadCalendarAsync()
    {
        _allEvents = await CalendarService.LoadEventsAsync();
        BuildCalendarDays();
    }

    private void BuildCalendarDays()
    {
        CalendarDays.Clear();
        CurrentMonthText = _displayedMonth.ToString("yyyy년 M월");

        var firstOfMonth = _displayedMonth;
        var startOffset = (int)firstOfMonth.DayOfWeek;
        var gridStart = firstOfMonth.AddDays(-startOffset);

        for (int i = 0; i < 42; i++)
        {
            var date = gridStart.AddDays(i);
            var dayEvents = _allEvents.Where(e => e.Date.Date == date.Date).OrderBy(e => e.HourText).ToList();

            const int maxShown = 2;
            var summaries = dayEvents.Take(maxShown)
                .Select(e => $"{e.HourText}  {(string.IsNullOrWhiteSpace(e.Title) ? e.TaskType : e.Title)}")
                .ToList();
            var extra = dayEvents.Count - maxShown;

            CalendarDays.Add(new CalendarDayCell
            {
                Day = date.Day,
                Date = date,
                IsCurrentMonth = date.Month == firstOfMonth.Month,
                IsToday = date.Date == DateTime.Today,
                HasEvents = dayEvents.Count > 0,
                EventSummaries = summaries,
                ExtraCountText = extra > 0 ? $"+{extra}개" : ""
            });
        }
    }

    [RelayCommand]
    private void PrevMonth()
    {
        _displayedMonth = _displayedMonth.AddMonths(-1);
        BuildCalendarDays();
    }

    [RelayCommand]
    private void NextMonth()
    {
        _displayedMonth = _displayedMonth.AddMonths(1);
        BuildCalendarDays();
    }

    [RelayCommand]
    private void SelectDay(CalendarDayCell cell)
    {
        SelectedDate = cell.Date;
        RefreshSelectedDateEvents();
        IsDayPopupOpen = true;
    }

    private void RefreshSelectedDateEvents()
    {
        SelectedDateEvents.Clear();
        if (SelectedDate is null) return;

        foreach (var e in _allEvents.Where(e => e.Date.Date == SelectedDate.Value.Date).OrderBy(e => e.HourText))
            SelectedDateEvents.Add(e);
    }

    [RelayCommand]
    private void OpenAddForm()
    {
        EventTitle = "";
        SelectedAuthor = null;
        SelectedTaskType = "";
        SelectedStartHour = "";
        SelectedEndHour = "";
        DetailText = "";
        FormErrorText = "";
        IsAddFormOpen = true;

        _ = LoadAuthorOptionsAsync();
    }

    [RelayCommand]
    private void CloseAddForm() => IsAddFormOpen = false;

    [RelayCommand]
    private void CloseDayPopup()
    {
        IsDayPopupOpen = false;
        IsAddFormOpen = false;
    }

    [RelayCommand]
    private void PickAuthor(RegisteredUser author) => SelectedAuthor = author;

    [RelayCommand]
    private async Task SaveEvent()
    {
        if (SelectedDate is null) return;

        if (string.IsNullOrWhiteSpace(EventTitle))
        {
            FormErrorText = "제목을 입력해주세요.";
            return;
        }
        if (SelectedAuthor is null)
        {
            FormErrorText = "작성자를 선택해주세요.";
            return;
        }
        if (string.IsNullOrEmpty(SelectedTaskType))
        {
            FormErrorText = "업무 종류를 선택해주세요.";
            return;
        }
        if (string.IsNullOrEmpty(SelectedStartHour) || string.IsNullOrEmpty(SelectedEndHour))
        {
            FormErrorText = "시작/종료 시간을 선택해주세요.";
            return;
        }
        if (string.Compare(SelectedEndHour, SelectedStartHour, StringComparison.Ordinal) <= 0)
        {
            FormErrorText = "종료 시간은 시작 시간보다 늦어야 합니다.";
            return;
        }

        var evt = new CalendarEvent
        {
            Title = EventTitle.Trim(),
            Date = SelectedDate.Value.Date,
            StaffName = SelectedAuthor.DisplayName,
            StaffTitle = SelectedAuthor.Role,
            TaskType = SelectedTaskType,
            HourText = $"{SelectedStartHour}-{SelectedEndHour}",
            Detail = DetailText
        };

        await CalendarService.AddEventAsync(evt);

        BuildCalendarDays();
        RefreshSelectedDateEvents();
        IsAddFormOpen = false;
    }

    [RelayCommand]
    private async Task DeleteEvent(CalendarEvent evt)
    {
        await CalendarService.DeleteEventAsync(evt.Id);

        BuildCalendarDays();
        RefreshSelectedDateEvents();
    }
}
