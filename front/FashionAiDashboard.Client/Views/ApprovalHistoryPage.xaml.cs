using FashionAiDashboard.Client.ViewModels;

namespace FashionAiDashboard.Client.Views;

public partial class ApprovalHistoryPage : ContentPage
{
    public ApprovalHistoryPage()
    {
        InitializeComponent();
        BindingContext = new ApprovalHistoryViewModel();
    }
}