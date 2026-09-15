using FashionAiDashboard.Client.ViewModels;

namespace FashionAiDashboard.Client.Views;

public partial class DataLookupPage : ContentPage
{
    public DataLookupPage()
    {
        InitializeComponent();
        BindingContext = new DataLookupViewModel();
    }
}