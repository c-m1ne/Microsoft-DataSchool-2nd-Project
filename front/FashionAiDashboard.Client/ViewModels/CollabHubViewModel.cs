using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FashionAiDashboard.Client.Models;
using FashionAiDashboard.Client.Services;

namespace FashionAiDashboard.Client.ViewModels;

public partial class CollabHubViewModel : ObservableObject
{
    public ObservableCollection<StaffMember> StaffList { get; }
    public ObservableCollection<StaffMember> FilteredStaffList { get; } = new();
    public ObservableCollection<BoardPost> BoardPosts { get; } = new();

    // ===== 협업 허브 가운데 패널 탭 ('게시물' / '승인 대기') =====
    // '파일' 자리를 대체 — 대기 중인 위험재고 재발주 승인 요청을 Teams로 나가지 않고도
    // 앱 안에서 바로 훑어볼 수 있게 한다 (2026-09-28, 상단 내비 배지와 별개).
    public ObservableCollection<DataverseReorderRecommendation> PendingApprovals { get; } = new();

    [ObservableProperty] private CollabHubBoardTab selectedBoardTab = CollabHubBoardTab.Posts;
    public bool IsPostsTabSelected => SelectedBoardTab == CollabHubBoardTab.Posts;
    public bool IsPendingApprovalTabSelected => SelectedBoardTab == CollabHubBoardTab.PendingApproval;

    partial void OnSelectedBoardTabChanged(CollabHubBoardTab value)
    {
        OnPropertyChanged(nameof(IsPostsTabSelected));
        OnPropertyChanged(nameof(IsPendingApprovalTabSelected));
    }

    [RelayCommand] private void SelectPostsTab() => SelectedBoardTab = CollabHubBoardTab.Posts;
    [RelayCommand] private void SelectPendingApprovalTab() => SelectedBoardTab = CollabHubBoardTab.PendingApproval;

    public StaffMember CurrentUser { get; }

    [ObservableProperty] private StaffMember? selectedStaff;
    public ObservableCollection<ChatMessage> ChatMessages { get; } = new();

    public bool IsBoardView => SelectedStaff is null;
    public bool IsChatView => SelectedStaff is not null;

    [ObservableProperty] private string staffSearchText = "";

    // ===== 좌/우 패널 열고 닫기 =====
    // 폰(아이폰)에서는 좌/우 패널이 컬럼이 아니라 전체 화면 오버레이 드로어(CollabHubPage.xaml의
    // OnIdiom Phone 값 참고)라 기본은 닫힌 상태로 시작하고, 컬럼 폭은 항상 0으로 둔다.
    private static readonly bool IsPhone = DeviceInfo.Idiom == DeviceIdiom.Phone;

    [ObservableProperty] private bool isLeftPanelOpen = !IsPhone;
    [ObservableProperty] private bool isRightPanelOpen = !IsPhone;

    public GridLength LeftColumnWidth => IsLeftPanelOpen && !IsPhone ? new GridLength(260) : new GridLength(0);
    public GridLength RightColumnWidth => IsRightPanelOpen && !IsPhone ? new GridLength(240) : new GridLength(0);

    partial void OnIsLeftPanelOpenChanged(bool value) => OnPropertyChanged(nameof(LeftColumnWidth));
    partial void OnIsRightPanelOpenChanged(bool value) => OnPropertyChanged(nameof(RightColumnWidth));

    [RelayCommand] private void ToggleLeftPanel() => IsLeftPanelOpen = !IsLeftPanelOpen;
    [RelayCommand] private void ToggleRightPanel() => IsRightPanelOpen = !IsRightPanelOpen;

    // ===== 게시물 작성 (Teams 스타일 서식 툴바, 버튼으로 여는 모달) =====
    [ObservableProperty] private bool isComposerOpen;
    [ObservableProperty] private string newPostTitle = "";
    [ObservableProperty] private string newPostContent = "";
    [ObservableProperty] private bool isPostBold;
    [ObservableProperty] private bool isPostItalic;
    [ObservableProperty] private bool isPostUnderline;
    [ObservableProperty] private bool isPostStrike;

    public FontAttributes ComposerFontAttributes =>
        (IsPostBold, IsPostItalic) switch
        {
            (true, true) => FontAttributes.Bold | FontAttributes.Italic,
            (true, false) => FontAttributes.Bold,
            (false, true) => FontAttributes.Italic,
            _ => FontAttributes.None
        };

    public TextDecorations ComposerTextDecorations =>
        (IsPostUnderline ? TextDecorations.Underline : TextDecorations.None) |
        (IsPostStrike ? TextDecorations.Strikethrough : TextDecorations.None);

    // ===== 채팅 입력 =====
    [ObservableProperty] private string newMessageText = "";
    [ObservableProperty] private string chatErrorText = "";
    public bool HasChatError => !string.IsNullOrEmpty(ChatErrorText);
    partial void OnChatErrorTextChanged(string value) => OnPropertyChanged(nameof(HasChatError));

    // 채팅은 실제 백엔드(app.chat_message)에 저장/조회한다 — 목업 스레드/자동응답 시뮬레이션은 제거됨.
    private readonly ChatApiService _chatApi = new();
    private readonly UserDirectoryApiService _userDirectory = new();
    private readonly CollabHubPostApiService _collabHubPostApi = new();
    private readonly IDataverseReorderService _reorderService = new DataverseReorderApiService();
    private int _threadLoadToken;

    // ===== Teams 승인 대기 카드 =====
    // 재발주 승인/반려는 Teams 카드 + Power Automate가 처리하는 구조라(ApprovalHistoryViewModel과
    // 동일한 데이터 소스), 여기서는 대기 건수만 보여주고 "Teams로 이동" 버튼은 Teams 앱을
    // 여는 것까지만 한다 — 특정 승인건으로 바로 스크롤/포커스하려면 Power Automate가 어댑티브
    // 카드를 올릴 때 그 메시지의 Teams 딥링크(permalink)를 Dataverse에 같이 저장해줘야 하는데,
    // 지금 스키마(DataverseReorderRecommendation)엔 그 값이 없어 프론트만으로는 구현 불가.
    [ObservableProperty] private int pendingApprovalCount;

    // ===== 신규 발주 도착 팝업 =====
    // 주기적으로(20초) 재발주 추천 건수를 다시 조회해서, Pending 건수가 이전보다 늘어나 있으면
    // "새로 들어온 발주"가 있다고 보고 토스트 팝업을 띄운다. 특정 건을 식별하는 게 아니라
    // 단순히 Pending 총 건수의 증가분만 보는 근사치 방식 — 백엔드에 실시간 이벤트/웹훅이 없어
    // 폴링으로 흉내낸 것이다.
    [ObservableProperty] private bool isNewOrderPopupVisible;
    [ObservableProperty] private string newOrderPopupText = "";

    private IDispatcherTimer? _pendingPollTimer;
    private bool _pendingCountInitialized;

    // 좌측 채팅 상대 목록이 비어있을 때 안내 문구 — StaffList 자체가 비었는지(아직 다른 실제
    // 계정이 없음) 검색 결과만 없는 건지 구분해서 보여준다.
    public string EmptyStaffListMessage => StaffList.Count == 0
        ? "아직 채팅 가능한 다른 계정이 없습니다.\n다른 사람이 로그인하면 자동으로 여기에 나타납니다."
        : "검색 결과가 없습니다.";

    private static readonly string[] AvatarColors = { "#111827", "#F33283", "#4B5563", "#FF80B4", "#1F2937", "#9CA3AF" };

    public CollabHubViewModel()
    {
        // 채팅 상대 목록 — 목업이 아니라 실제로 로그인해서 역할이 확인된 계정만 나온다
        // (app.registered_user 기반, 일정 추가 폼의 작성자 드롭다운과 같은 명부를 공유).
        StaffList = new ObservableCollection<StaffMember>();

        CurrentUser = CurrentUserService.Current is not null
            ? new StaffMember
            {
                Name = CurrentUserService.Current.DisplayName,
                Title = CurrentUserService.Current.Title,
                Department = "로그인 계정",
                Initial = CurrentUserService.Current.Initial,
                AvatarColorHex = "#F33283",
                EmailPlaceholder = "",
                IsOnline = true
            }
            : new StaffMember { Name = "알 수 없음", Title = "", Department = "", Initial = "?", AvatarColorHex = "#9CA3AF", IsOnline = false };

        ApplyStaffFilter();

        _ = LoadStaffListAsync();
        _ = LoadBoardPostsAsync();
        _ = LoadPendingApprovalCountAsync();
        StartPolling();
    }

    private async Task LoadPendingApprovalCountAsync()
    {
        var all = await _reorderService.GetReorderRecommendationsAsync();
        ApplyPendingApprovals(all);
        _pendingCountInitialized = true;
    }

    // Pending 건수 갱신 + '승인 대기' 탭 목록(PendingApprovals) 갱신을 한 곳에서 처리.
    // 최신순(CreatedAt desc)으로 정렬 — 방금 도착한 Teams 카드가 맨 위에 오도록.
    private void ApplyPendingApprovals(List<DataverseReorderRecommendation> all)
    {
        var pending = all.Where(r => r.Status == RecommendationStatus.Pending)
                          .OrderByDescending(r => r.CreatedAt)
                          .ToList();

        PendingApprovals.Clear();
        foreach (var r in pending)
            PendingApprovals.Add(r);

        PendingApprovalCount = pending.Count;
    }

    // 협업 허브 화면에 머무는 동안에만 폴링한다 — 페이지가 사라지면 CollabHubPage.xaml.cs의
    // OnDisappearing에서 StopPolling을 호출해 타이머를 반드시 멈춰야 한다(안 그러면 다른 탭으로
    // 이동해도 타이머가 백그라운드에서 계속 돌면서 매 방문마다 하나씩 쌓인다).
    public void StartPolling()
    {
        if (_pendingPollTimer is not null) return;
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null) return;

        _pendingPollTimer = dispatcher.CreateTimer();
        _pendingPollTimer.Interval = TimeSpan.FromSeconds(20);
        _pendingPollTimer.Tick += async (_, _) =>
        {
            // async void Tick — 서비스가 네트워크 예외만 잡으므로(JSON 파싱 오류 등은 그대로 올라옴)
            // 여기서 막지 않으면 앱이 종료된다. 실패하면 다음 틱에 재시도.
            try { await PollPendingApprovalsAsync(); }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[CollabHub] 승인 대기 폴링 실패: {ex.Message}"); }
        };
        _pendingPollTimer.Start();
    }

    public void StopPolling()
    {
        _pendingPollTimer?.Stop();
        _pendingPollTimer = null;
    }

    private async Task PollPendingApprovalsAsync()
    {
        var all = await _reorderService.GetReorderRecommendationsAsync();
        var newCount = all.Count(r => r.Status == RecommendationStatus.Pending);

        if (_pendingCountInitialized && newCount > PendingApprovalCount)
        {
            var delta = newCount - PendingApprovalCount;
            NewOrderPopupText = $"승인/반려 {delta}건 대기중";
            IsNewOrderPopupVisible = true;
        }

        ApplyPendingApprovals(all);
        _pendingCountInitialized = true;
    }

    [RelayCommand]
    private void DismissNewOrderPopup() => IsNewOrderPopupVisible = false;

    // 팝업의 "Teams로 이동" 버튼은 팝업을 닫고 나서 기존 OpenTeamsCommand 로직을 그대로 탄다 —
    // 우측 패널의 "Teams로 이동" 버튼과 동작이 완전히 같다.
    [RelayCommand]
    private async Task GoToTeamsFromPopup()
    {
        IsNewOrderPopupVisible = false;
        await OpenTeams();
    }

    [RelayCommand]
    private async Task OpenTeams()
    {
        // Launcher.OpenAsync는 iOS/MacCatalyst에서 Teams 앱이 없으면 예외 대신 false를 반환한다
        // — 예외만 잡으면 브라우저 폴백이 안 타서(시뮬레이터 등) 탭해도 아무 반응이 없었다.
        bool opened;
        try
        {
            opened = await Launcher.Default.OpenAsync(new Uri("msteams://"));
        }
        catch
        {
            opened = false;
        }

        if (opened) return;

        try
        {
            await Launcher.Default.OpenAsync(new Uri("https://teams.microsoft.com/"));
        }
        catch
        {
            // 열 수 있는 Teams 앱/브라우저가 없으면 조용히 무시 — 버튼은 그대로 남아있어 재시도 가능.
        }
    }

    private async Task LoadStaffListAsync()
    {
        var users = await _userDirectory.GetRegisteredUsersAsync();
        var myId = CurrentUserService.Current?.ObjectId;

        StaffList.Clear();
        foreach (var u in users)
        {
            // 나 자신과는 채팅할 수 없으니 목록에서 제외
            if (!string.IsNullOrEmpty(myId) && u.ObjectId == myId) continue;
            StaffList.Add(ToStaffMember(u));
        }

        OnPropertyChanged(nameof(EmptyStaffListMessage));
        ApplyStaffFilter();
    }

    private static StaffMember ToStaffMember(RegisteredUser u)
    {
        var colorIndex = Math.Abs(u.ObjectId.GetHashCode()) % AvatarColors.Length;
        return new StaffMember
        {
            Id = u.ObjectId,
            Name = u.DisplayName,
            Title = u.Role,
            Department = "Solar Team",
            Initial = string.IsNullOrEmpty(u.DisplayName) ? "?" : u.DisplayName[..1],
            AvatarColorHex = AvatarColors[colorIndex],
            EmailPlaceholder = "",
            IsOnline = true
        };
    }

    private async Task LoadBoardPostsAsync()
    {
        // CollabHubService(로컬 저장소)가 사용자가 직접 쓴 게시글의 유일한 출처 — 최초 실행 시에는
        // 내부적으로 시드 데이터를 저장해 두므로 여기서는 그 결과를 그대로 반영하면 됨
        var list = await CollabHubService.LoadBoardPostsAsync();
        BoardPosts.Clear();
        foreach (var p in list)
            BoardPosts.Add(p);

        // Dataverse CollabHubPost(재발주 승인/반려 알림)는 왕복이 느릴 수 있어(DataverseReorderApiService
        // 주석 참고, 20초 넘긴 사례 있음) 로컬 게시글을 먼저 보여준 뒤 비동기로 얹는다.
        _ = LoadSystemPostsAsync();
    }

    private async Task LoadSystemPostsAsync()
    {
        var records = await _collabHubPostApi.GetPostsAsync();

        // 최신순으로 이미 정렬돼 온 목록(records[0]이 최신)을 맨 위에서부터 쌓는다 —
        // 뒤에서부터 Insert(0, ...)해야 최종적으로 records[0]이 맨 위에 남는다.
        for (var i = records.Count - 1; i >= 0; i--)
            BoardPosts.Insert(0, ToSystemBoardPost(records[i]));
    }

    private static BoardPost ToSystemBoardPost(CollabHubPostRecord record)
    {
        var isApproved = record.PostType == "Approved";
        return new BoardPost
        {
            Id = $"system-{record.Id}",
            Author = new StaffMember
            {
                Name = "재발주 승인 알림",
                Title = isApproved ? "승인 처리됨" : "반려 처리됨",
                Department = "System",
                Initial = isApproved ? "승" : "반",
                AvatarColorHex = isApproved ? "#16A34A" : "#DC2626",
                IsOnline = false
            },
            TimeText = record.CreatedAt.HasValue ? record.CreatedAt.Value.ToLocalTime().ToString("MM/dd HH:mm") : "",
            Content = record.Message ?? "",
            IsSystemPost = true
        };
    }

    partial void OnStaffSearchTextChanged(string value) => ApplyStaffFilter();

    private void ApplyStaffFilter()
    {
        FilteredStaffList.Clear();
        var q = StaffSearchText?.Trim() ?? "";

        var source = string.IsNullOrEmpty(q)
            ? StaffList
            : StaffList.Where(s =>
                s.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                s.Title.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                s.Department.Contains(q, StringComparison.OrdinalIgnoreCase));

        foreach (var s in source)
            FilteredStaffList.Add(s);
    }

    partial void OnIsPostBoldChanged(bool value) => OnPropertyChanged(nameof(ComposerFontAttributes));
    partial void OnIsPostItalicChanged(bool value) => OnPropertyChanged(nameof(ComposerFontAttributes));
    partial void OnIsPostUnderlineChanged(bool value) => OnPropertyChanged(nameof(ComposerTextDecorations));
    partial void OnIsPostStrikeChanged(bool value) => OnPropertyChanged(nameof(ComposerTextDecorations));

    [RelayCommand] private void TogglePostBold() => IsPostBold = !IsPostBold;
    [RelayCommand] private void TogglePostItalic() => IsPostItalic = !IsPostItalic;
    [RelayCommand] private void TogglePostUnderline() => IsPostUnderline = !IsPostUnderline;
    [RelayCommand] private void TogglePostStrike() => IsPostStrike = !IsPostStrike;

    [RelayCommand]
    private void OpenComposer() => IsComposerOpen = true;

    [RelayCommand]
    private void CloseComposer()
    {
        IsComposerOpen = false;
        NewPostTitle = "";
        NewPostContent = "";
        IsPostBold = false;
        IsPostItalic = false;
        IsPostUnderline = false;
        IsPostStrike = false;
    }

    [RelayCommand]
    private async Task SubmitPostAsync()
    {
        if (string.IsNullOrWhiteSpace(NewPostContent)) return;

        var post = new BoardPost
        {
            Id = Guid.NewGuid().ToString(),
            Author = CurrentUser,
            TimeText = "방금 전",
            Title = NewPostTitle.Trim(),
            Content = NewPostContent.Trim(),
            FontAttributes = ComposerFontAttributes,
            TextDecorations = ComposerTextDecorations
        };

        BoardPosts.Insert(0, post);
        await CollabHubService.AddBoardPostAsync(post);

        CloseComposer();
    }

    [RelayCommand]
    private async Task DeletePostAsync(BoardPost post)
    {
        // 시스템 알림(IsSystemPost)은 로컬 저장소에 존재하지 않는 읽기 전용 항목 — XAML에서
        // 버튼 자체를 숨기지만(CanDelete), 혹시 모를 경로 대비 여기서도 한 번 더 막는다.
        if (post.IsSystemPost) return;

        BoardPosts.Remove(post);
        await CollabHubService.DeleteBoardPostAsync(post.Id);
    }

    partial void OnSelectedStaffChanged(StaffMember? value)
    {
        OnPropertyChanged(nameof(IsBoardView));
        OnPropertyChanged(nameof(IsChatView));

        ChatMessages.Clear();
        NewMessageText = "";
        ChatErrorText = "";
        if (value is null) return;

        // 폰: 드로어에서 대화 상대를 고르면 드로어를 닫아 바로 채팅 화면이 보이게 한다.
        if (IsPhone) IsLeftPanelOpen = false;

        _ = LoadThreadAsync(value);
    }

    private async Task LoadThreadAsync(StaffMember staff)
    {
        var token = ++_threadLoadToken;

        var messages = await _chatApi.GetThreadAsync(staff.Id);

        // 다른 대화로 이미 이동했다면 뒤늦게 도착한 결과는 반영하지 않음
        if (token != _threadLoadToken || SelectedStaff?.Id != staff.Id) return;

        ChatErrorText = messages.Count == 0 ? _chatApi.LastErrorMessage ?? "" : "";

        ChatMessages.Clear();
        foreach (var m in messages)
            ChatMessages.Add(m);
    }

    [RelayCommand]
    private async Task SendMessageAsync()
    {
        if (string.IsNullOrWhiteSpace(NewMessageText) || SelectedStaff is null) return;

        var staff = SelectedStaff;
        var text = NewMessageText.Trim();
        NewMessageText = "";

        // 낙관적으로 먼저 화면에 표시하고, 실제 저장에 실패하면 되돌린다
        // (백엔드가 꺼져 있거나 로그인 세션이 만료된 경우).
        var optimistic = new ChatMessage { IsFromMe = true, Text = text, TimeText = FormatNowKorean() };
        ChatMessages.Add(optimistic);
        ChatErrorText = "";

        var saved = await _chatApi.SendAsync(staff.Id, text);
        if (saved is null)
        {
            ChatMessages.Remove(optimistic);
            NewMessageText = text;
            ChatErrorText = _chatApi.LastErrorMessage ?? "메시지 전송에 실패했습니다.";
        }
    }

    private static string FormatNowKorean()
    {
        var now = DateTime.Now;
        var period = now.Hour < 12 ? "오전" : "오후";
        var hour12 = now.Hour % 12;
        if (hour12 == 0) hour12 = 12;
        return $"{period} {hour12}:{now.Minute:00}";
    }

    [RelayCommand]
    private void SelectStaff(StaffMember staff) => SelectedStaff = staff;

    [RelayCommand]
    private void BackToBoard() => SelectedStaff = null;
}
