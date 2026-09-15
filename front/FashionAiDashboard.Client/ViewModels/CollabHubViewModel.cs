using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FashionAiDashboard.Client.Models;
using FashionAiDashboard.Client.Services;

namespace FashionAiDashboard.Client.ViewModels;

public partial class CollabHubViewModel : ObservableObject
{
    public ObservableCollection<StaffMember> StaffList { get; }
    public ObservableCollection<BoardPost> BoardPosts { get; }

    public StaffMember CurrentUser { get; }

    [ObservableProperty] private StaffMember? selectedStaff;
    public ObservableCollection<ChatMessage> ChatMessages { get; } = new();

    public bool IsBoardView => SelectedStaff is null;
    public bool IsChatView => SelectedStaff is not null;

    private readonly List<ChatThread> _allThreads;

    public CollabHubViewModel()
    {
        StaffList = new ObservableCollection<StaffMember>(MockDataService.GetStaffMembers());
        BoardPosts = new ObservableCollection<BoardPost>(MockDataService.GetBoardPosts());
        _allThreads = MockDataService.GetChatThreads();

        CurrentUser = CurrentUserService.Current is not null
            ? new StaffMember
            {
                Name = CurrentUserService.Current.DisplayName,
                Title = CurrentUserService.Current.Title,
                Department = "로그인 계정",
                Initial = CurrentUserService.Current.Initial,
                AvatarColorHex = "#F33283",
                EmailPlaceholder = ""
            }
            : StaffList.FirstOrDefault(s => s.Name == "이나경") ?? StaffList.First();
    }

    partial void OnSelectedStaffChanged(StaffMember? value)
    {
        OnPropertyChanged(nameof(IsBoardView));
        OnPropertyChanged(nameof(IsChatView));

        ChatMessages.Clear();
        if (value is null) return;

        var thread = _allThreads.FirstOrDefault(t => t.Staff.Id == value.Id);
        if (thread is null) return;

        foreach (var m in thread.Messages)
            ChatMessages.Add(m);
    }

    [RelayCommand]
    private void SelectStaff(StaffMember staff) => SelectedStaff = staff;

    [RelayCommand]
    private void BackToBoard() => SelectedStaff = null;
}