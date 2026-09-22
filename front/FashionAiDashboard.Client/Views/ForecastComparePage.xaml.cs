using FashionAiDashboard.Client.Graphics;
using FashionAiDashboard.Client.ViewModels;

namespace FashionAiDashboard.Client.Views;

public partial class ForecastComparePage : ContentPage
{
    private readonly ForecastLineChartDrawable _lineDrawable = new();
    private readonly LabeledBarChartDrawable _barDrawable = new();
    private readonly ForecastCompareViewModel _vm;

    public ForecastComparePage()
    {
        InitializeComponent();
        TopNav.SetActiveRoute("forecastcompare");

        _vm = new ForecastCompareViewModel();
        BindingContext = _vm;

        ForecastChartView.Drawable = _lineDrawable;
        _vm.ChartUpdated += OnChartUpdated;
        OnChartUpdated();

        CategoryErrorChartView.Drawable = _barDrawable;
        _barDrawable.Bars = _vm.CategoryErrorBars
            .Select(b => (b.CategoryCode, b.ErrorRatePercent, $"{b.ErrorRatePercent:F1}%"))
            .ToList();
        CategoryErrorChartView.Invalidate();
    }

    private void OnChartUpdated()
    {
        _lineDrawable.Points = _vm.ChartPoints;
        ForecastChartView.Invalidate();
    }
}
