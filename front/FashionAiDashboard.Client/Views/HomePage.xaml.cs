using FashionAiDashboard.Client.Graphics;
using FashionAiDashboard.Client.Helpers;
using FashionAiDashboard.Client.ViewModels;

namespace FashionAiDashboard.Client.Views;

public partial class HomePage : ContentPage
{
    public HomePage()
    {
        InitializeComponent();

        var vm = new HomeViewModel();
        BindingContext = vm;

        SalesTrendView.Drawable = new SimpleLineChartDrawable { Values = vm.SalesTrendValues };
        CategoryInventoryView.Drawable = new SimpleBarChartDrawable { Bars = vm.CategoryInventoryBars };

        HoverEffect.Attach(SalesTrendCard);
        HoverEffect.Attach(CategoryInventoryCard);

        BuildKpiCards(vm);
    }

    private static T GetResource<T>(string key, T fallback)
    {
        if (Application.Current?.Resources.TryGetValue(key, out var value) == true && value is T typed)
            return typed;
        return fallback;
    }

    private void BuildKpiCards(HomeViewModel vm)
    {
        var cardStyle = GetResource<Style?>("ChartCardStyle", null);
        var accentColor = GetResource("Accent", Colors.HotPink);
        var mutedColor = GetResource("TextMuted", Colors.Gray);
        var primaryColor = GetResource("TextPrimary", Colors.Black);

        for (int i = 0; i < vm.KpiCards.Count; i++)
        {
            var card = vm.KpiCards[i];

            var border = new Border { HeightRequest = 140 };
            if (cardStyle is not null) border.Style = cardStyle;

            var grid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitionCollection { new(3), new(GridLength.Star) },
                ColumnSpacing = 12
            };

            var bar = new Border
            {
                BackgroundColor = accentColor,
                StrokeThickness = 0,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 2 }
            };
            Grid.SetColumn(bar, 0);

            var stack = new VerticalStackLayout { Spacing = 6, VerticalOptions = LayoutOptions.Center };
            stack.Add(new Label { Text = card.Title, FontSize = 11.5, TextColor = mutedColor });
            stack.Add(new Label { Text = card.ValueText, FontSize = 21, FontAttributes = FontAttributes.Bold, TextColor = primaryColor });
            stack.Add(new Label { Text = card.SubText, FontSize = 11, FontAttributes = FontAttributes.Bold, TextColor = accentColor });
            Grid.SetColumn(stack, 1);

            grid.Add(bar);
            grid.Add(stack);
            border.Content = grid;

            HoverEffect.Attach(border);

            Grid.SetColumn(border, i);
            KpiCardsGrid.Add(border);
        }
    }
}