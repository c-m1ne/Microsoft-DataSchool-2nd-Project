using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FashionAiDashboard.Client.Models;
using FashionAiDashboard.Client.Services;

namespace FashionAiDashboard.Client.ViewModels;

public partial class HomeViewModel : ObservableObject
{
    public ObservableCollection<KpiCardItem> KpiCards { get; }
    public List<double> SalesTrendValues { get; }
    public List<(string Label, double Value)> CategoryInventoryBars { get; }

    [ObservableProperty] private string currentMonthText = "";
    public ObservableCollection<CalendarDayCell> CalendarDays { get; } = new();

    [ObservableProperty] private DateTime? selectedDate;
    [ObservableProperty] private bool isDayPopupOpen;
    [ObservableProperty] private bool isAddFormOpen;
    public ObservableCollection<CalendarEvent> SelectedDateEvents { get; } = new();

    public List<StaffMember> StaffOptions { get; }
    public List<string> TaskTypeOptions { get; } = new()
    {
        "발주요청", "초도발주", "가격변경", "프로모션기획",
        "CS이슈처리", "재고이관", "샘플수정요청", "반품정책예외승인"
    };
    public List<string> HourOptions { get; } = Enumerable.Range(9, 13).Select(h => $"{h:00}:00").ToList();

    [ObservableProperty] private StaffMember? selectedStaff;
    [ObservableProperty] private string selectedTaskType = "";
    [ObservableProperty] private string selectedStartHour = "";
    [ObservableProperty] private string selectedEndHour = "";
    [ObservableProperty] private string detailText = "";
    [ObservableProperty] private string formErrorText = "";

    private DateTime _displayedMonth = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private List<CalendarEvent> _allEvents = new();

    public HomeViewModel()
    {
        KpiCards = new ObservableCollection<KpiCardItem>(MockDataService.GetKpiCards());
        SalesTrendValues = MockDataService.GetSalesTrend().Select(p => (double)p.Revenue).ToList();
        CategoryInventoryBars = MockDataService.GetCategoryInventory()
            .Select(c => (c.CategoryCode, (double)c.Quantity))
            .ToList();

        StaffOptions = MockDataService.GetStaffMembers();

        BuildCalendarDays();
        _ = LoadCalendarAsync();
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
                .Select(e => $"{e.HourText}  {e.StaffName} · {e.TaskType}")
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
        SelectedStaff = null;
        SelectedTaskType = "";
        SelectedStartHour = "";
        SelectedEndHour = "";
        DetailText = "";
        FormErrorText = "";
        IsAddFormOpen = true;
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
    private void PickStaff(StaffMember staff) => SelectedStaff = staff;

    [RelayCommand]
    private void PickTaskType(string type) => SelectedTaskType = type;

    [RelayCommand]
    private async Task SaveEvent()
    {
        if (SelectedDate is null) return;

        if (SelectedStaff is null)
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
            Date = SelectedDate.Value.Date,
            StaffName = SelectedStaff.Name,
            StaffTitle = SelectedStaff.Title,
            TaskType = SelectedTaskType,
            HourText = $"{SelectedStartHour}-{SelectedEndHour}",
            Detail = DetailText
        };

        // 주의: _allEvents는 CalendarService의 캐시 리스트와 같은 객체를 참조하므로
        // 여기서 직접 Add하지 않는다 (중복 저장 방지). 서비스 호출만으로 양쪽에 반영됨.
        await CalendarService.AddEventAsync(evt);

        BuildCalendarDays();
        RefreshSelectedDateEvents();
        IsAddFormOpen = false;
    }

    [RelayCommand]
    private async Task DeleteEvent(CalendarEvent evt)
    {
        // 위와 같은 이유로, 서비스 호출만으로 _allEvents도 함께 갱신됨
        await CalendarService.DeleteEventAsync(evt.Id);

        BuildCalendarDays();
        RefreshSelectedDateEvents();
    }
}