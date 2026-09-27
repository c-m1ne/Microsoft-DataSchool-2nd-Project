using System.Globalization;
using Microsoft.Maui.Controls.Shapes;

namespace FashionAiDashboard.Client.Controls;

// 홈 대시보드 헤더의 "대시보드 기간" 캘린더 — 날짜 하나를 탭하면 시작일이 되고,
// 그다음 탭한 날짜가 종료일로 확정되면서 RangeApplied가 발행된다.
// HomePage가 이걸 받아서 HomeViewModel의 ApplyDateRangeCommand를 실행해 기존 KPI/차트
// WebView들에 필터를 다시 쏘는 구조 그대로 재사용한다(재임베드 없음).
public partial class DashboardRangeCalendar : ContentView
{
    public static readonly BindableProperty RangeStartProperty =
        BindableProperty.Create(nameof(RangeStart), typeof(DateTime), typeof(DashboardRangeCalendar),
            DateTime.Today.AddDays(-13), BindingMode.TwoWay, propertyChanged: OnRangeChanged);

    public static readonly BindableProperty RangeEndProperty =
        BindableProperty.Create(nameof(RangeEnd), typeof(DateTime), typeof(DashboardRangeCalendar),
            DateTime.Today, BindingMode.TwoWay, propertyChanged: OnRangeChanged);

    public DateTime RangeStart
    {
        get => (DateTime)GetValue(RangeStartProperty);
        set => SetValue(RangeStartProperty, value);
    }

    public DateTime RangeEnd
    {
        get => (DateTime)GetValue(RangeEndProperty);
        set => SetValue(RangeEndProperty, value);
    }

    // 두 번째 날짜를 탭해서 범위 선택이 끝나면 발행된다.
    public event Action<DateTime, DateTime>? RangeApplied;

    private DateTime _displayMonth;
    private bool _awaitingRangeEnd;
    private static readonly Color AccentColor = Color.FromArgb("#F33283");
    private static readonly Color RangeTintColor = Color.FromArgb("#26F33283");

    public DashboardRangeCalendar()
    {
        InitializeComponent();
        _displayMonth = new DateTime(RangeEnd.Year, RangeEnd.Month, 1);
        BuildCalendar();
    }

    private static void OnRangeChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is DashboardRangeCalendar cal)
            cal.BuildCalendar();
    }

    private void OnPrevMonthClicked(object? sender, EventArgs e)
    {
        _displayMonth = _displayMonth.AddMonths(-1);
        BuildCalendar();
    }

    private void OnNextMonthClicked(object? sender, EventArgs e)
    {
        _displayMonth = _displayMonth.AddMonths(1);
        BuildCalendar();
    }

    private void BuildCalendar()
    {
        if (MonthLabel is null || DaysGrid is null || RangeSummaryLabel is null)
            return;

        MonthLabel.Text = _displayMonth.ToString("yyyy년 M월", CultureInfo.InvariantCulture);
        RangeSummaryLabel.Text = $"{RangeStart:yyyy.MM.dd} ~ {RangeEnd:yyyy.MM.dd}"
            + (_awaitingRangeEnd ? " (종료일 선택 중…)" : "");

        DaysGrid.Children.Clear();

        var firstOfMonth = new DateTime(_displayMonth.Year, _displayMonth.Month, 1);
        // 월요일 시작 기준 오프셋(월=0 ... 일=6).
        var leadingBlank = ((int)firstOfMonth.DayOfWeek + 6) % 7;
        var lastOfMonth = firstOfMonth.AddMonths(1).AddDays(-1);

        var cellDate = firstOfMonth.AddDays(-leadingBlank);

        for (int row = 0; row < 6; row++)
        {
            var rowHasCurrentMonthDay = false;

            for (int col = 0; col < 7; col++)
            {
                var date = cellDate;
                var isCurrentMonth = date.Month == _displayMonth.Month && date.Year == _displayMonth.Year;
                if (isCurrentMonth) rowHasCurrentMonthDay = true;

                var cell = BuildDayCell(date, isCurrentMonth);
                Grid.SetRow(cell, row);
                Grid.SetColumn(cell, col);
                DaysGrid.Children.Add(cell);
                cellDate = cellDate.AddDays(1);
            }

            // 이번 달을 다 그렸고(cellDate가 다음달로 넘어갔고) 방금 그린 줄이
            // 전부 다음 달이었다면(이번 달 날짜가 하나도 없었다면) 6번째 줄은 생략한다.
            if (!rowHasCurrentMonthDay && cellDate.Date > lastOfMonth)
                break;
        }
    }

    private View BuildDayCell(DateTime date, bool isCurrentMonth)
    {
        var isToday = date.Date == DateTime.Today;
        var inRange = date.Date >= RangeStart.Date && date.Date <= RangeEnd.Date;
        var isRangeEdge = date.Date == RangeStart.Date || date.Date == RangeEnd.Date;

        var border = new Border
        {
            HeightRequest = 34,
            WidthRequest = 34,
            Padding = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 17 },
            StrokeThickness = (isToday && !isRangeEdge) ? 1.5 : 0,
            Stroke = (isToday && !isRangeEdge) ? AccentColor : Colors.Transparent,
            BackgroundColor = isRangeEdge ? AccentColor : (inRange ? RangeTintColor : Colors.Transparent)
        };

        var label = new Label
        {
            Text = date.Day.ToString(),
            FontSize = 13,
            FontAttributes = isRangeEdge ? FontAttributes.Bold : FontAttributes.None,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            TextColor = !isCurrentMonth
                ? GetResource("TextDisabled", Colors.Gray)
                : isRangeEdge
                    ? Colors.White
                    : GetResource("TextPrimary", Colors.White)
        };

        border.Content = label;

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => OnDayTapped(date);
        border.GestureRecognizers.Add(tap);

        return border;
    }

    private static Color GetResource(string key, Color fallback)
        => Application.Current?.Resources.TryGetValue(key, out var value) == true && value is Color c ? c : fallback;

    private void OnDayTapped(DateTime date)
    {
        if (!_awaitingRangeEnd)
        {
            // 첫 탭: 새 시작일 — 끝일은 일단 같은 날로 둔다.
            RangeStart = date.Date;
            RangeEnd = date.Date;
            _awaitingRangeEnd = true;
            BuildCalendar();
            return;
        }

        // 두 번째 탭: 시작일보다 이전 날짜면 시작일을 앞당기고,
        // 이후 날짜면 끝일로 확정한다.
        if (date.Date < RangeStart.Date)
            RangeStart = date.Date;
        else
            RangeEnd = date.Date;

        _awaitingRangeEnd = false;
        BuildCalendar();
        RangeApplied?.Invoke(RangeStart, RangeEnd);
    }
}
