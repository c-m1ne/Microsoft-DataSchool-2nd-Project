using FashionAiDashboard.Client.Services;

namespace FashionAiDashboard.Client.Views;

public partial class SettingsPage : ContentPage
{
    public SettingsPage()
    {
        InitializeComponent();
        RefreshSelection();
    }

    private void RefreshSelection()
    {
        var isLight = ThemeService.CurrentTheme == ThemeService.Light;

        DarkCheckLabel.IsVisible = !isLight;
        LightCheckLabel.IsVisible = isLight;

        var accent = Application.Current?.Resources.TryGetValue("Accent", out var a) == true && a is Color accentColor
            ? accentColor
            : Colors.HotPink;
        var borderDefault = Application.Current?.Resources.TryGetValue("BorderDefault", out var b) == true && b is Color borderColor
            ? borderColor
            : Colors.Gray;

        DarkOption.Stroke = new SolidColorBrush(!isLight ? accent : borderDefault);
        LightOption.Stroke = new SolidColorBrush(isLight ? accent : borderDefault);
    }

    private void OnDarkTapped(object? sender, TappedEventArgs e)
    {
        ThemeService.SetTheme(ThemeService.Dark);
        RefreshSelection();
    }

    private void OnLightTapped(object? sender, TappedEventArgs e)
    {
        ThemeService.SetTheme(ThemeService.Light);
        RefreshSelection();
    }

    private async void OnCloseClicked(object? sender, EventArgs e)
    {
        await Navigation.PopModalAsync();
    }
}
