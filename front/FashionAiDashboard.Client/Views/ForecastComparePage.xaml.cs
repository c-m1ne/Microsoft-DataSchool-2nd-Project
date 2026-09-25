using FashionAiDashboard.Client.Graphics;
using FashionAiDashboard.Client.ViewModels;
using Microsoft.Maui.Controls.Shapes;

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
        RefreshCategoryBars();

        BuildPeriodPills();
        BuildCategoryPills();
    }

    private void OnChartUpdated()
    {
        _lineDrawable.Points = _vm.ChartPoints;
        ForecastChartView.Invalidate();
        RefreshCategoryBars();
    }

    private void RefreshCategoryBars()
    {
        _barDrawable.Bars = _vm.CategoryErrorBars
            .Select(b => (b.CategoryCode, b.ErrorRatePercent, $"{b.ErrorRatePercent:F1}%"))
            .ToList();
        CategoryErrorChartView.Invalidate();
    }

    // ===== 알약(pill) 버튼 — Picker 대신 사진1 목업 스타일로 코드에서 직접 그린다 =====

    private void BuildPeriodPills()
    {
        PeriodPillsLayout.Children.Clear();
        foreach (var option in _vm.PeriodOptions)
        {
            var selected = option == _vm.SelectedPeriod;
            var pill = CreatePill(option, selected, selectedBg: "Accent", selectedText: "White",
                unselectedBg: "Surface", unselectedText: "TextMuted");
            pill.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(() => { _vm.SelectedPeriod = option; BuildPeriodPills(); })
            });
            PeriodPillsLayout.Children.Add(pill);
        }
    }

    private void BuildCategoryPills()
    {
        CategoryPillsLayout.Children.Clear();
        foreach (var option in _vm.CategoryOptions)
        {
            var selected = option == _vm.SelectedCategory;
            var pill = CreatePill(option, selected, selectedBg: "TextPrimary", selectedText: "OffBlack",
                unselectedBg: "Surface", unselectedText: "TextMuted");
            pill.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(() => { _vm.SelectedCategory = option; BuildCategoryPills(); })
            });
            CategoryPillsLayout.Children.Add(pill);
        }
    }

    private static Border CreatePill(string text, bool selected, string selectedBg, string selectedText, string unselectedBg, string unselectedText)
    {
        var border = new Border
        {
            BackgroundColor = Res(selected ? selectedBg : unselectedBg),
            Stroke = selected ? Colors.Transparent : Res("BorderDefault"),
            StrokeThickness = selected ? 0 : 1,
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
            Padding = new Thickness(14, 7),
            Margin = new Thickness(0, 0, 8, 8)
        };
        border.Content = new Label
        {
            Text = text,
            FontSize = 13,
            TextColor = Res(selected ? selectedText : unselectedText)
        };
        return border;
    }

    private static Color Res(string key) => (Color)Application.Current!.Resources[key];
}
