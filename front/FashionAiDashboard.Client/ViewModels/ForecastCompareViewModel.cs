using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FashionAiDashboard.Client.Models;
using FashionAiDashboard.Client.Services;

namespace FashionAiDashboard.Client.ViewModels;

// 2026-09-26: 예측대조 탭 설계서(나경) 8절 반영 — 메인 차트 · 요약 카드는 실제
// ForecastController(/api/forecast/*)로 교체했다. 카테고리 오차 막대 · SKU 표는
// 설계서 8.2절에 "실 데이터 없음 · 나경 결정 예정"이라고 명시되어 있어 당분간
// MockDataService 그대로 둔다 — 그래서 이 화면은 실데이터+목업이 같이 있다.
public partial class ForecastCompareViewModel : ObservableObject
{
    private readonly IForecastDataService _forecastService;

    [ObservableProperty] private bool isLoading;
    [ObservableProperty] private string validationPeriodText = "";
    [ObservableProperty] private string mapeText = "0.0%";
    [ObservableProperty] private string achievementRateText = "0%";
    [ObservableProperty] private Color achievementRateColor = Colors.White;

    // 목업(사진1) 반영 — Picker 2개 대신 Period/Category를 알약(pill) 버튼 목록으로 노출.
    public List<string> PeriodOptions { get; } = new() { "최근 7일", "최근 14일", "최근 21일", "직접 입력" };
    // 카테고리 필터는 실 데이터엔 아직 적용 안 됨(설계서 8.2절) — 사진과 맞추기 위해 UI만 유지.
    public List<string> CategoryOptions { get; } = new() { "전체", "TOP", "PNT", "OUT", "DRS", "CLR", "ACC" };

    [ObservableProperty] private string selectedPeriod = "최근 21일";
    [ObservableProperty] private string selectedCategory = "전체";

    [ObservableProperty] private bool isCustomPeriod;
    [ObservableProperty] private DateTime customStartDate = DateTime.Today.AddDays(-21);
    [ObservableProperty] private DateTime customEndDate = DateTime.Today;

    [ObservableProperty] private ObservableCollection<CategoryErrorBar> categoryErrorBars = new();
    [ObservableProperty] private string categoryChartCaption = "";
    [ObservableProperty] private ObservableCollection<SkuErrorItem> skuErrorList = new();
    [ObservableProperty] private string highlightedSkuCode = "없음";

    public List<(DateTime Date, double Actual, double? Predicted)> ChartPoints { get; private set; } = new();

    public event Action? ChartUpdated;

    public ForecastCompareViewModel() : this(new ForecastApiService()) { }

    // 카테고리 필터 클릭 시 SKU 표를 다시 필터링할 수 있도록 전체 목록을 따로 들고 있는다.
    private List<SkuErrorItem> _allSkuItems = new();

    // 화면 전환/필터 변경이 겹쳐 눌렸을 때 먼저 보낸 요청의 응답이 늦게 도착해 최신 화면을
    // 덮어써버리는 것(간헐적 "데이터를 가져오지 못했습니다")을 막기 위한 세대 카운터.
    private int _loadGeneration;

    public ForecastCompareViewModel(IForecastDataService forecastService)
    {
        _forecastService = forecastService;

        // 카테고리 오차 막대 · SKU 표는 그대로 Mock (설계서 8.2절, 실 데이터 없음).
        var mockPoints = MockDataService.GetForecastPoints();
        _allSkuItems = MockDataService.GetSkuErrorItems();
        SkuErrorList = new ObservableCollection<SkuErrorItem>(_allSkuItems);
        RecalcCategoryErrors(mockPoints);

        _ = LoadCompareAsync();
    }

    partial void OnSelectedPeriodChanged(string value)
    {
        IsCustomPeriod = value == "직접 입력";
        _ = LoadCompareAsync();
    }

    partial void OnCustomStartDateChanged(DateTime value) { if (SelectedPeriod == "직접 입력") _ = LoadCompareAsync(); }
    partial void OnCustomEndDateChanged(DateTime value) { if (SelectedPeriod == "직접 입력") _ = LoadCompareAsync(); }

    // 카테고리 필터는 실 예측 데이터엔 아직 적용 안 됨(설계서 8.2절, 나경 결정 예정)이라
    // 상단 실측/예측 그래프는 바뀌지 않는다 — 대신 Mock 기반인 SKU 표를 필터링하고,
    // 카테고리별 오차율 막대에서 선택된 카테고리를 하이라이트해서 "눌러도 아무 반응이 없는"
    // 것처럼 보이던 문제를 없앤다.
    partial void OnSelectedCategoryChanged(string value)
    {
        SkuErrorList = new ObservableCollection<SkuErrorItem>(
            value == "전체" ? _allSkuItems : _allSkuItems.Where(x => x.CategoryCode == value));
        ChartUpdated?.Invoke();
    }

    private (DateTime From, DateTime To) ComputeRange()
    {
        var to = DateTime.Today;
        return SelectedPeriod switch
        {
            "최근 7일" => (to.AddDays(-6), to),
            "최근 14일" => (to.AddDays(-13), to),
            "최근 21일" => (to.AddDays(-20), to),
            "직접 입력" => (CustomStartDate.Date, CustomEndDate.Date),
            _ => (to.AddDays(-20), to)
        };
    }

    private async Task LoadCompareAsync()
    {
        var generation = ++_loadGeneration;
        IsLoading = true;
        var (from, to) = ComputeRange();

        // compare/summary를 순서대로 기다리면 왕복이 두 번 직렬로 이어져 화면 전환이 느려 보인다.
        // 서로 독립된 요청이라 동시에 보내고 같이 기다린다.
        var compareTask = _forecastService.GetCompareAsync(from, to);
        var summaryTask = _forecastService.GetSummaryAsync(from, to);
        await Task.WhenAll(compareTask, summaryTask);

        // 그 사이 기간/카테고리를 또 바꿔서 더 최신 요청이 나갔다면, 늦게 도착한 이 결과는 버린다.
        if (generation != _loadGeneration) return;

        var points = compareTask.Result;
        var summary = summaryTask.Result;

        ChartPoints = points.Select(p => (p.Date, (double)p.Actual, (double?)p.Predicted)).ToList();
        ChartUpdated?.Invoke();

        if (summary is not null)
        {
            ValidationPeriodText = $"{summary.From:MM/dd} ~ {summary.To:MM/dd} ({(summary.To - summary.From).Days + 1}일)";
            MapeText = $"{summary.WeeklyMapeM2Plus:F1}%";
            AchievementRateText = $"{summary.AchievementRatePercent}%";
            AchievementRateColor = summary.AchievementRatePercent >= 100
                ? (Color?)Application.Current?.Resources["StatusApproved"] ?? Colors.LightGreen
                : (Color?)Application.Current?.Resources["TextPrimary"] ?? Colors.White;
        }
        else
        {
            // 백엔드 연결 실패 — 화면은 비워 두고 로그만 남긴다(ReorderApiService와 같은 패턴).
            ValidationPeriodText = "데이터를 가져오지 못했습니다";
            MapeText = "-";
            AchievementRateText = "-";
        }

        IsLoading = false;
    }

    private void RecalcCategoryErrors(List<ForecastPoint> mockPoints)
    {
        var categories = new[] { "TOP", "PNT", "OUT", "DRS", "CLR", "ACC" };
        var thresholds = new Dictionary<string, double> { ["TOP"] = 22, ["PNT"] = 28, ["CLR"] = 15 };

        var bars = new List<CategoryErrorBar>();
        foreach (var cat in categories)
        {
            var pts = mockPoints.Where(p => p.CategoryCode == cat).ToList();
            var mape = pts.Count == 0
                ? 0
                : pts.Average(p => Math.Abs(p.Actual - p.Predicted) / (double)Math.Max(1, p.Actual)) * 100;

            bars.Add(new CategoryErrorBar
            {
                CategoryCode = cat,
                ErrorRatePercent = Math.Round(mape, 1),
                ThresholdPercent = thresholds.TryGetValue(cat, out var t) ? t : (double?)null
            });
        }
        CategoryErrorBars = new ObservableCollection<CategoryErrorBar>(bars);

        var axisMax = Math.Ceiling(bars.Max(b => b.ErrorRatePercent) / 2) * 2;
        var niche = bars.Where(b => b.CategoryCode is "ACC" or "DRS").OrderByDescending(b => b.ErrorRatePercent).First();
        CategoryChartCaption = $"축 0~{axisMax:F0}% · NICHE 비중 높은 {niche.CategoryCode}가 계절 민감도로 오차율이 큼";
    }

    [RelayCommand]
    private void SelectSku(SkuErrorItem item)
    {
        HighlightedSkuCode = item.SkuCode;
    }
}
