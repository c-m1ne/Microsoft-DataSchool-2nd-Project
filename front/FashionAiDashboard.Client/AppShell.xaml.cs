using FashionAiDashboard.Client.Services;
using FashionAiDashboard.Client.Views;

namespace FashionAiDashboard.Client;

public partial class AppShell : Shell
{
    private Border? _selectedBorder;
    private Dictionary<Border, string> _routes = new();

    public AppShell()
    {
        InitializeComponent();

        _routes = new Dictionary<Border, string>
        {
            [NavHome] = "home",
            [NavCollab] = "collabhub",
            [NavApproval] = "approvalhistory",
            [NavForecast] = "forecastcompare",
            [NavLookup] = "datalookup"
        };

        foreach (var pair in _routes)
        {
            var border = pair.Key;
            var route = pair.Value;
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (s, e) => await NavigateTo(border, route);
            border.GestureRecognizers.Add(tap);
        }

        SetSelected(NavHome);
        LoadCurrentUser();

        var logoutTap = new TapGestureRecognizer();
        logoutTap.Tapped += OnLogoutTapped;
        ProfileFooter.GestureRecognizers.Add(logoutTap);
    }

    private void LoadCurrentUser()
    {
        var user = CurrentUserService.Current;
        if (user is null) return;

        ProfileInitialLabel.Text = user.Initial;
        ProfileNameLabel.Text = user.DisplayName;
        ProfileTitleLabel.Text = user.Title;
    }

    private void OnLogoutTapped(object? sender, TappedEventArgs e)
    {
        CurrentUserService.Current = null;

        if (Application.Current?.Windows.Count > 0)
        {
            Application.Current.Windows[0].Page = new AuthFlowPage();
        }
    }

    private static T GetResource<T>(string key, T fallback)
    {
        if (Application.Current?.Resources.TryGetValue(key, out var value) == true && value is T typed)
            return typed;
        return fallback;
    }

    private async Task NavigateTo(Border border, string route)
    {
        SetSelected(border);
        await Shell.Current.GoToAsync($"//{route}");
    }

    private void SetSelected(Border border)
    {
        var surfaceColor = GetResource("Surface", Colors.Black);
        var accentColor = GetResource("Accent", Colors.HotPink);
        var buttonIdleColor = Color.FromArgb("#0DFFFFFF");

        if (_selectedBorder is not null)
        {
            _selectedBorder.BackgroundColor = buttonIdleColor;
            _selectedBorder.Shadow = null;
        }

        border.BackgroundColor = surfaceColor;
        border.Shadow = new Shadow
        {
            Brush = new SolidColorBrush(accentColor),
            Opacity = 0.35f,
            Radius = 20,
            Offset = new Point(0, 6)
        };

        foreach (var b in _routes.Keys)
        {
            if (b != border && b.BackgroundColor != buttonIdleColor)
                b.BackgroundColor = buttonIdleColor;
        }

        _selectedBorder = border;
    }
}