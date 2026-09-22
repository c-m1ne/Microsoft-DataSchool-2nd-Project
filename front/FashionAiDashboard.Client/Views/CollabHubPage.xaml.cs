using FashionAiDashboard.Client.ViewModels;

namespace FashionAiDashboard.Client.Views;

public partial class CollabHubPage : ContentPage
{
    public CollabHubPage()
    {
        InitializeComponent();
        TopNav.SetActiveRoute("collabhub");
        BindingContext = new CollabHubViewModel();
    }
}
