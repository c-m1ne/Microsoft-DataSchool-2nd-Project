using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FashionAiDashboard.Client.Models;
using FashionAiDashboard.Client.Services;

namespace FashionAiDashboard.Client.ViewModels;

public partial class ForecastCompareViewModel : ObservableObject
{
    private List<ForecastPoint> _allPoints = new();

    [ObservableProperty] private string validationPeriodText = "";
    [ObservableProperty] private string mapeText = "0.0%";
    [ObservableProperty] private string achievementRateText = "0%";

    public List<string> PeriodOptions { get; } = new() { "최근 7일", "전체 held-out 기간" };
    public List<string> CategoryOptions { get; } = new() { "전체", "TOP", "PNT", "OUT", "DRS", "CLR", "ACC" };

    [ObservableProperty] private string selectedPeriod = "전체 held-out 기간";
    [ObservableProperty] private string selectedCategory = "전체";

    [ObservableProperty] private ObservableCollection<CategoryErrorBar> categoryErrorBars = new();
    [ObservableProperty] private ObservableCollection<SkuErrorItem> skuErrorList = new();
    [ObservableProperty] private string highlightedSkuCode = "없음";

    public List<(DateTime Date, double Actual, double Predicted)> ChartPoints { get; private set; } = new();

    public event Action? ChartUpdated;

    public ForecastCompareViewModel()
    {
        _allPoints = MockDataService.GetForecastPoints();
        SkuErrorList = new ObservableCollection<SkuErrorItem>(MockDataService.GetSkuErrorItems());

        var minDate = _allPoints.Min(p => p.Date);
        var maxDate = _allPoints.Max(p => p.Date);
        ValidationPeriodText = $"{minDate:MM/dd} ~ {maxDate:MM/dd}";

        RecalcCategoryErrors();
        RecalcChart();
    }

    partial void OnSelectedPeriodChanged(string value) => RecalcChart();
    partial void OnSelectedCategoryChanged(string value) => RecalcChart();

    private void RecalcCategoryErrors()
    {
        var categories = new[] { "TOP", "PNT", "OUT", "DRS", "CLR", "ACC" };
        var thresholds = new Dictionary<string, double> { ["TOP"] = 22, ["PNT"] = 28, ["CLR"] = 15 };

        var bars = new List<CategoryErrorBar>();
        foreach (var cat in categories)
        {
            var pts = _allPoints.Where(p => p.CategoryCode == cat).ToList();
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

        var overallMape = _allPoints.Average(p => Math.Abs(p.Actual - p.Predicted) / (double)Math.Max(1, p.Actual)) * 100;
        MapeText = $"{overallMape:F1}%";

        const double targetAccuracy = 85.0;
        var achievedAccuracy = 100 - overallMape;
        var achievementRate = achievedAccuracy / targetAccuracy * 100;
        AchievementRateText = $"{achievementRate:F0}%";
    }

    private void RecalcChart()
    {
        IEnumerable<ForecastPoint> pts = _allPoints;

        if (SelectedCategory != "전체")
            pts = pts.Where(p => p.CategoryCode == SelectedCategory);

        var grouped = pts.GroupBy(p => p.Date)
            .Select(g => new { Date = g.Key, Actual = g.Sum(x => x.Actual), Predicted = g.Sum(x => x.Predicted) })
            .OrderBy(x => x.Date)
            .ToList();

        if (SelectedPeriod == "최근 7일")
            grouped = grouped.TakeLast(7).ToList();

        ChartPoints = grouped.Select(g => (g.Date, (double)g.Actual, (double)g.Predicted)).ToList();
        ChartUpdated?.Invoke();
    }

    [RelayCommand]
    private void SelectSku(SkuErrorItem item)
    {
        HighlightedSkuCode = item.SkuCode;
    }
}