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

        // "그래프 안보이는 현상" 수정: 기간 변경 등으로 데이터가 비동기로 갱신되는 도중에
        // Invalidate가 호출되면(레이아웃이 아직 자리잡기 전) 빈 화면으로 남는 경우가 있었다.
        // 레이아웃 패스가 끝난 뒤 한 번 더 무효화해 확실히 다시 그리도록 보정한다.
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(80), () =>
        {
            if (ForecastChartView.IsVisible)
                ForecastChartView.Invalidate();
        });
    }

    private void RefreshCategoryBars()
    {
        _barDrawable.Bars = _vm.CategoryErrorBars
            .Select(b => (b.CategoryCode, b.ErrorRatePercent, $"{b.ErrorRatePercent:F1}%"))
            .ToList();
        // "전체"가 아니면 선택된 카테고리 막대만 강조하고 나머지는 흐리게 — 카테고리 필터를
        // 눌러도 아무 반응이 없어 보이던 문제를 SKU 표 필터링과 함께 해결한다.
        _barDrawable.HighlightLabel = _vm.SelectedCategory == "전체" ? null : _vm.SelectedCategory;
        CategoryErrorChartView.Invalidate();

        // 위와 동일한 이유로 카테고리 막대 차트도 한 번 더 보정한다.
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(80), () =>
        {
            if (CategoryErrorChartView.IsVisible)
                CategoryErrorChartView.Invalidate();
        });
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
