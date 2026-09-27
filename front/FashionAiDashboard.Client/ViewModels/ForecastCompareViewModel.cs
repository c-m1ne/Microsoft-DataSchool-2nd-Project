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
// 2026-09-27 (1차): 카테고리 필터를 눌러도 상단 차트가 안 바뀌던 문제 — 나경님이 만들어 둔
// v_forecast_category_daily 뷰(전체 예측 × 카테고리 비중, 참고값)를 쓰는
// /api/forecast/category-compare로 상단 차트도 카테고리별로 갱신하도록 바꿨다.
// 2026-09-27 (2차): 카테고리별 오차율 막대 그래프도 같은 뷰 기반 /api/forecast/category-error-
// summary로 교체 — 이제 Mock은 SKU 표에만 남아 있다.
// 평균 오차율(MAPE) 요약 카드는 나경님 요청대로 카테고리와 무관하게 항상 전체 기준 유지.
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
    public List<string> CategoryOptions { get; } = new() { "전체", "TOP", "PNT", "OUT", "DRS", "CLR", "ACC" };

    // 카테고리별 오차율 막대 그래프 대상 카테고리 목록("전체" 제외).
    private static readonly string[] BarCategories = { "TOP", "PNT", "OUT", "DRS", "CLR", "ACC" };
    // 막대 위에 그리는 기준선(임계치) — 데이터가 아니라 화면 디자인용 고정값이라 그대로 둔다.
    private static readonly Dictionary<string, double> BarThresholds = new() { ["TOP"] = 22, ["PNT"] = 28, ["CLR"] = 15 };

    [ObservableProperty] private string selectedPeriod = "최근 21일";
    [ObservableProperty] private string selectedCategory = "전체";

    [ObservableProperty] private bool isCustomPeriod;
    [ObservableProperty] private DateTime customStartDate = DateTime.Today.AddDays(-21);
    [ObservableProperty] private DateTime customEndDate = DateTime.Today;

    [ObservableProperty] private ObservableCollection<CategoryErrorBar> categoryErrorBars = new();
    [ObservableProperty] private string categoryChartCaption = "";
    [ObservableProperty] private ObservableCollection<SkuErrorItem> skuErrorList = new();
    [ObservableProperty] private string highlightedSkuCode = "없음";

    // 상단 차트가 지금 카테고리 참고값(전체 예측 × 비중)을 보여주고 있는지 — "전체"를 고르면 false.
    [ObservableProperty] private bool isCategoryEstimated;
    [ObservableProperty] private string categoryEstimateNoteText = "";

    public List<(DateTime Date, double Actual, double? Predicted)> ChartPoints { get; private set; } = new();

    public event Action? ChartUpdated;

    public ForecastCompareViewModel() : this(new ForecastApiService()) { }

    // 카테고리 필터 클릭 시 SKU 표를 다시 필터링할 수 있도록 전체 목록을 따로 들고 있는다.
    // SKU별 오차 표는 설계서 8.2절 그대로 Mock 유지(범위 밖).
    private List<SkuErrorItem> _allSkuItems = new();

    // 화면 전환/필터 변경이 겹쳐 눌렸을 때 먼저 보낸 요청의 응답이 늦게 도착해 최신 화면을
    // 덮어써버리는 것(간헐적 "데이터를 가져오지 못했습니다")을 막기 위한 세대 카운터.
    private int _loadGeneration;

    // summary(평균 오차율 등)와 카테고리별 오차율 막대는 "선택된 기간"에만 의존하고
    // 카테고리 선택과는 무관한데, 예전엔 카테고리만 바꿔도 이 둘을 매번 다시 불러왔다.
    // 특히 summary 호출이 느려서(로그 기준 4초 가까이) 카테고리 전환마다 가장 느린 호출을
    // 불필요하게 다시 기다리는 게 체감 지연의 대부분이었다(2026-09-27). 같은 기간이면
    // 캐시를 재사용해서 카테고리만 바꿀 땐 category-compare 호출 하나만 기다리면 되게 줄인다.
    private (DateTime From, DateTime To)? _periodCacheKey;
    private ForecastSummary? _cachedSummary;
    private List<ForecastCategoryErrorRate>? _cachedErrorRates;

    public ForecastCompareViewModel(IForecastDataService forecastService)
    {
        _forecastService = forecastService;

        _allSkuItems = MockDataService.GetSkuErrorItems();
        SkuErrorList = new ObservableCollection<SkuErrorItem>(_allSkuItems);

        _ = LoadCompareAsync();
    }

    partial void OnSelectedPeriodChanged(string value)
    {
        IsCustomPeriod = value == "직접 입력";
        _ = LoadCompareAsync();
    }

    partial void OnCustomStartDateChanged(DateTime value) { if (SelectedPeriod == "직접 입력") _ = LoadCompareAsync(); }
    partial void OnCustomEndDateChanged(DateTime value) { if (SelectedPeriod == "직접 입력") _ = LoadCompareAsync(); }

    // 카테고리 필터 — SKU 표(Mock)를 다시 필터링하고, 상단 차트도 선택된 카테고리의
    // 참고값(/api/forecast/category-compare)으로 다시 불러온다("전체"면 원본 집계 예측).
    partial void OnSelectedCategoryChanged(string value)
    {
        SkuErrorList = new ObservableCollection<SkuErrorItem>(
            value == "전체" ? _allSkuItems : _allSkuItems.Where(x => x.CategoryCode == value));
        _ = LoadCompareAsync();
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
        var category = SelectedCategory;

        // 요약 카드(평균 오차율 등)와 카테고리별 오차율 막대는 나경님 요청대로 카테고리와
        // 무관하게 항상 "선택된 기간" 기준으로만 계산된다 — 기간이 그대로인데 카테고리만
        // 바꿨다면 다시 물어볼 필요가 없어서 캐시를 재사용한다.
        var periodKey = (from, to);
        var periodCached = _periodCacheKey == periodKey;

        var summaryTask = periodCached
            ? Task.FromResult(_cachedSummary)
            : _forecastService.GetSummaryAsync(from, to);
        var errorSummaryTask = periodCached && _cachedErrorRates is not null
            ? Task.FromResult(_cachedErrorRates!)
            : _forecastService.GetCategoryErrorSummaryAsync(from, to);

        List<ForecastComparePoint>? overallPoints = null;
        ForecastCategoryCompareResult? categoryResult = null;

        if (category == "전체")
        {
            var compareTask = _forecastService.GetCompareAsync(from, to);
            await Task.WhenAll(compareTask, summaryTask, errorSummaryTask);
            overallPoints = compareTask.Result;
        }
        else
        {
            var categoryTask = _forecastService.GetCategoryCompareAsync(from, to, category);
            await Task.WhenAll(categoryTask, summaryTask, errorSummaryTask);
            categoryResult = categoryTask.Result;
        }

        // 그 사이 기간/카테고리를 또 바꿔서 더 최신 요청이 나갔다면, 늦게 도착한 이 결과는 버린다.
        if (generation != _loadGeneration) return;

        // 방금 새로 받아온 값이면(캐시를 안 썼으면) 다음 카테고리 전환을 위해 캐시에 담아둔다.
        // summary가 실패(null)했을 땐 그 실패를 캐시하지 않는다 — 다음 카테고리 클릭에서
        // 다시 시도할 기회를 남겨둔다.
        if (!periodCached && summaryTask.Result is not null)
        {
            _periodCacheKey = periodKey;
            _cachedSummary = summaryTask.Result;
            _cachedErrorRates = errorSummaryTask.Result;
        }

        if (overallPoints is not null)
        {
            ChartPoints = overallPoints.Select(p => (p.Date, (double)p.Actual, (double?)p.Predicted)).ToList();
            IsCategoryEstimated = false;
        }
        else if (categoryResult is not null)
        {
            ChartPoints = categoryResult.Points.Select(p => (p.Date, (double)p.Actual, (double?)p.Predicted)).ToList();
            IsCategoryEstimated = categoryResult.IsEstimated;
        }
        else
        {
            ChartPoints = new List<(DateTime, double, double?)>();
            IsCategoryEstimated = false;
        }

        CategoryEstimateNoteText = IsCategoryEstimated
            ? $"{category} 값은 전체 예측 × 카테고리 비중으로 계산된 참고값입니다"
            : "";

        ApplyCategoryErrorBars(errorSummaryTask.Result);
        ChartUpdated?.Invoke();

        var summary = summaryTask.Result;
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

    // 카테고리별 오차율 막대 그래프 — v_forecast_category_daily 기반 /api/forecast/
    // category-error-summary 응답을 반영한다(2026-09-27, Mock에서 실데이터로 교체).
    // 값이 없는 카테고리는 0%로 표시한다(선택 기간에 해당 카테고리 예측이 아직 없다는 뜻).
    private void ApplyCategoryErrorBars(List<ForecastCategoryErrorRate> rates)
    {
        var byCode = rates.ToDictionary(r => r.CategoryCode, r => r.ErrorRatePercent);

        var bars = BarCategories.Select(cat => new CategoryErrorBar
        {
            CategoryCode = cat,
            ErrorRatePercent = byCode.TryGetValue(cat, out var v) ? Math.Round(v, 1) : 0,
            ThresholdPercent = BarThresholds.TryGetValue(cat, out var t) ? t : (double?)null
        }).ToList();

        CategoryErrorBars = new ObservableCollection<CategoryErrorBar>(bars);

        var maxBar = bars.OrderByDescending(b => b.ErrorRatePercent).First();
        if (maxBar.ErrorRatePercent <= 0)
        {
            CategoryChartCaption = "선택한 기간에 카테고리별 예측 데이터가 없습니다";
            return;
        }

        var axisMax = Math.Max(2, Math.Ceiling(maxBar.ErrorRatePercent / 2) * 2);
        CategoryChartCaption = $"축 0~{axisMax:F0}% · {maxBar.CategoryCode} 카테고리 오차율이 {maxBar.ErrorRatePercent:F1}%로 가장 큼 (참고값)";
    }

    [RelayCommand]
    private void SelectSku(SkuErrorItem item)
    {
        HighlightedSkuCode = item.SkuCode;
    }
}
