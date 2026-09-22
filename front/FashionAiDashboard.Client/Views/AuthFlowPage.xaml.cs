using FashionAiDashboard.Client.Models;
using FashionAiDashboard.Client.ViewModels;

namespace FashionAiDashboard.Client.Views;

public partial class AuthFlowPage : ContentPage
{
    private readonly AuthViewModel _vm;
    private bool _splashPlayed;

    public AuthFlowPage()
    {
        InitializeComponent();
        _vm = new AuthViewModel();
        BindingContext = _vm;
        _vm.LoginSucceeded += OnLoginSucceeded;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_splashPlayed) return;
        _splashPlayed = true;
        await PlaySplashAsync();
    }

    private async Task PlaySplashAsync()
    {
        // 1단계: 로고 + 로딩바가 자동으로 차오른다.
        await Task.Delay(200);
        await SplashProgressBar.ProgressTo(1, 2600, Easing.CubicInOut);
        await Task.Delay(200);

        // 1 -> 2단계 크로스페이드
        TypingLayer.IsVisible = true;
        await Task.WhenAll(
            LogoSplashLayer.FadeTo(0, 500, Easing.CubicInOut),
            TypingLayer.FadeTo(1, 500, Easing.CubicInOut)
        );
        LogoSplashLayer.IsVisible = false;

        // 2단계: "Solar for Microsoft"를 한 글자씩 보여준다.
        const string text = "Solar for Microsoft";
        SplashLabel.Text = "";
        foreach (var c in text)
        {
            SplashLabel.Text += c;
            await Task.Delay(110);
        }

        await Task.Delay(500);

        // 2 -> 3단계(로그인) 크로스페이드
        await CrossFadeToLoginAsync();
    }

    private async Task CrossFadeToLoginAsync()
    {
        LoginLayer.IsVisible = true;
        await Task.WhenAll(
            TypingLayer.FadeTo(0, 700, Easing.CubicInOut),
            LoginLayer.FadeTo(1, 700, Easing.CubicInOut)
        );
        TypingLayer.IsVisible = false;
    }

    private async void OnLoginSucceeded(UserAccount user)
    {
        await this.FadeTo(0, 400, Easing.CubicIn);

        if (Application.Current?.Windows.Count > 0)
        {
            Application.Current.Windows[0].Page = new AppShell();
        }
    }
}
