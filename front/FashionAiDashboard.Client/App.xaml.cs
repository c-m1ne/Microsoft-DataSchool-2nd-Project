using Microsoft.Extensions.DependencyInjection;
using FashionAiDashboard.Client.Services;
using FashionAiDashboard.Client.Views;

namespace FashionAiDashboard.Client;

public partial class App : Application
{
    public App()
    {
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
        {
            try
            {
                File.WriteAllText("/tmp/maui_crash.log", $"[AppDomain.UnhandledException]\n{e.ExceptionObject}");
            }
            catch { }
        };

        TaskScheduler.UnobservedTaskException += (s, e) =>
        {
            try
            {
                File.WriteAllText("/tmp/maui_crash.log", $"[TaskScheduler.UnobservedTaskException]\n{e.Exception}");
            }
            catch { }
        };

        InitializeComponent();
        ThemeService.Initialize();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        try
        {
            return new Window(new AuthFlowPage());
        }
        catch (Exception ex)
        {
            File.WriteAllText("/tmp/maui_crash.log", $"[CreateWindow Exception]\n{ex}");
            throw;
        }
    }
}