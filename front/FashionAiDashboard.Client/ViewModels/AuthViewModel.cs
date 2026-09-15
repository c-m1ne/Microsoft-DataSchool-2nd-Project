using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FashionAiDashboard.Client.Models;
using FashionAiDashboard.Client.Services;

namespace FashionAiDashboard.Client.ViewModels;

public partial class AuthViewModel : ObservableObject
{
    private readonly IAuthService _authService;

    [ObservableProperty] private string username = "";
    [ObservableProperty] private string password = "";
    [ObservableProperty] private string errorText = "";
    [ObservableProperty] private bool isBusy;

    public event Action<UserAccount>? LoginSucceeded;

    public AuthViewModel() : this(new MockAuthService()) { }

    public AuthViewModel(IAuthService authService)
    {
        _authService = authService;
    }

    [RelayCommand]
    private async Task Login()
    {
        if (IsBusy) return;
        ErrorText = "";

        if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
        {
            ErrorText = "아이디와 비밀번호를 입력해주세요.";
            return;
        }

        IsBusy = true;
        var result = await _authService.LoginAsync(Username, Password);
        IsBusy = false;

        if (result.Success && result.User is not null)
        {
            CurrentUserService.Current = result.User;
            LoginSucceeded?.Invoke(result.User);
        }
        else
        {
            ErrorText = result.ErrorMessage ?? "로그인에 실패했습니다.";
        }
    }
}