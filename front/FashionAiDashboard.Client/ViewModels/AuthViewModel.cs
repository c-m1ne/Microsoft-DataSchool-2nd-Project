using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FashionAiDashboard.Client.Models;
using FashionAiDashboard.Client.Services;

namespace FashionAiDashboard.Client.ViewModels;

public partial class AuthViewModel : ObservableObject
{
    private readonly IAuthService _authService;

    [ObservableProperty] private string errorText = "";
    [ObservableProperty] private bool isBusy;

    public event Action<UserAccount>? LoginSucceeded;

    public AuthViewModel() : this(new EntraAuthService()) { }

    public AuthViewModel(IAuthService authService)
    {
        _authService = authService;
    }

    [RelayCommand]
    private async Task Login()
    {
        if (IsBusy) return;
        ErrorText = "";
        IsBusy = true;

        var result = await _authService.LoginAsync();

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
