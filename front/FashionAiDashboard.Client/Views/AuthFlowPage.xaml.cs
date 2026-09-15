using FashionAiDashboard.Client.Graphics;
using FashionAiDashboard.Client.Models;
using FashionAiDashboard.Client.ViewModels;

namespace FashionAiDashboard.Client.Views;

public partial class AuthFlowPage : ContentPage
{
    private readonly AuthViewModel _vm;
    private readonly AuroraDrawable _aurora = new();
    private IDispatcherTimer? _auroraTimer;
    private bool _splashPlayed;

    private float _targetMouseX, _targetMouseY;
    private float _displayMouseX, _displayMouseY;

    public AuthFlowPage()
    {
        InitializeComponent();
        _vm = new AuthViewModel();
        BindingContext = _vm;
        _vm.LoginSucceeded += OnLoginSucceeded;

        AuroraView.Drawable = _aurora;
        GoToLoginButton.Clicked += async (s, e) => await CrossFadeToLoginAsync();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        StartAuroraAnimation();

        if (_splashPlayed) return;
        _splashPlayed = true;
        await PlaySplashAsync();
    }

    private void OnAuroraPointerMoved(object? sender, PointerEventArgs e)
    {
        var pos = e.GetPosition(RootGrid);
        if (pos is null || RootGrid.Width <= 0 || RootGrid.Height <= 0) return;

        _targetMouseX = (float)((pos.Value.X / RootGrid.Width) * 2 - 1);
        _targetMouseY = (float)((pos.Value.Y / RootGrid.Height) * 2 - 1);
    }

    private void StartAuroraAnimation()
    {
        if (_auroraTimer is not null) return;

        _auroraTimer = Dispatcher.CreateTimer();
        _auroraTimer.Interval = TimeSpan.FromMilliseconds(33);
        _auroraTimer.Tick += (s, e) =>
        {
            _aurora.TimeSeconds += 0.08f;

            _displayMouseX += (_targetMouseX - _displayMouseX) * 0.08f;
            _displayMouseY += (_targetMouseY - _displayMouseY) * 0.08f;
            _aurora.MouseX = _displayMouseX;
            _aurora.MouseY = _displayMouseY;

            AuroraView.Invalidate();
        };
        _auroraTimer.Start();
    }

    private void StopAuroraAnimation()
    {
        _auroraTimer?.Stop();
        _auroraTimer = null;
    }

    private async Task PlaySplashAsync()
    {
        const string text = "Solar for Microsoft";
        SplashLabel.Text = "";
        foreach (var c in text)
        {
            SplashLabel.Text += c;
            await Task.Delay(110);
        }

        await Task.Delay(400);
        GoToLoginButton.IsVisible = true;
        await GoToLoginButton.FadeTo(1, 500, Easing.CubicOut);
    }

    private async Task CrossFadeToLoginAsync()
    {
        LoginLayer.IsVisible = true;
        await Task.WhenAll(
            SplashLayer.FadeTo(0, 700, Easing.CubicInOut),
            LoginLayer.FadeTo(1, 700, Easing.CubicInOut)
        );
        SplashLayer.IsVisible = false;
    }

    private async void OnLoginSucceeded(UserAccount user)
    {
        StopAuroraAnimation();
        await this.FadeTo(0, 400, Easing.CubicIn);

        if (Application.Current?.Windows.Count > 0)
        {
            Application.Current.Windows[0].Page = new AppShell();
        }
    }
}