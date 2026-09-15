using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FashionAiDashboard.Client.Models;
using FashionAiDashboard.Client.Services;

namespace FashionAiDashboard.Client.ViewModels;

public partial class ApprovalHistoryViewModel : ObservableObject
{
    private const int PageSize = 20;
    private readonly IReorderDataService _dataService;
    private List<ReorderRecommendation> _all = new();

    // ===== 요약카드 4개 =====
    [ObservableProperty] private int pendingCount;
    [ObservableProperty] private int todayApprovedCount;
    [ObservableProperty] private string rejectionRateText = "0.0%";
    [ObservableProperty] private string avgProcessingTimeText = "0.0시간";

    // ===== 필터 옵션 =====
    public List<string> StatusOptions { get; } = new() { "전체", "대기", "승인", "반려" };
    public List<string> CategoryOptions { get; } = new() { "전체", "TOP", "PNT", "OUT", "DRS", "CLR", "ACC" };
    public List<string> TierOptions { get; } = new() { "전체", "HERO", "STEADY", "NICHE" };
    public List<string> SortOptions { get; } = new() { "위험도 높은순", "최신순", "추천수량 많은순" };

    [ObservableProperty] private string selectedStatus = "전체";
    [ObservableProperty] private string selectedCategory = "전체";
    [ObservableProperty] private string selectedTier = "전체";
    [ObservableProperty] private string selectedSort = "위험도 높은순";
    [ObservableProperty] private string searchText = "";
    [ObservableProperty] private int currentPage = 1;
    [ObservableProperty] private int totalPages = 1;
    [ObservableProperty] private bool isEmpty;
    [ObservableProperty] private ObservableCollection<ReorderRecommendation> pagedItems = new();

    // ===== 상세 드로어 =====
    [ObservableProperty] private bool isDrawerOpen;
    [ObservableProperty] private ReorderRecommendation? selectedItem;
    [ObservableProperty] private string rejectionReason = "";
    [ObservableProperty] private string drawerErrorText = "";

    public string PageIndicatorText => $"{CurrentPage} / {TotalPages} 페이지";

    public ApprovalHistoryViewModel() : this(new MockReorderDataService()) { }

    public ApprovalHistoryViewModel(IReorderDataService dataService)
    {
        _dataService = dataService;
        _ = LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        _all = await _dataService.GetReorderRecommendationsAsync();
        RecalcSummaryCards();
        ApplyFilters();
    }

    private void RecalcSummaryCards()
    {
        PendingCount = _all.Count(r => r.Status == RecommendationStatus.Pending);

        TodayApprovedCount = _all.Count(r =>
            r.Status == RecommendationStatus.Approved &&
            r.DecidedAt?.Date == DateTime.Today);

        var approved = _all.Count(r => r.Status == RecommendationStatus.Approved);
        var rejected = _all.Count(r => r.Status == RecommendationStatus.Rejected);
        var rejectionRate = (approved + rejected) == 0 ? 0 : (double)rejected / (approved + rejected) * 100;
        RejectionRateText = $"{rejectionRate:F1}%";

        var decided = _all.Where(r => r.DecidedAt.HasValue).ToList();
        var avgHours = decided.Count == 0 ? 0 : decided.Average(r => (r.DecidedAt!.Value - r.CreatedAt).TotalHours);
        AvgProcessingTimeText = $"{avgHours:F1}시간";
    }

    partial void OnSelectedStatusChanged(string value) => ResetPageAndApply();
    partial void OnSelectedCategoryChanged(string value) => ResetPageAndApply();
    partial void OnSelectedTierChanged(string value) => ResetPageAndApply();
    partial void OnSelectedSortChanged(string value) => ResetPageAndApply();
    partial void OnSearchTextChanged(string value) => ResetPageAndApply();

    private void ResetPageAndApply()
    {
        CurrentPage = 1;
        ApplyFilters();
    }

    private void ApplyFilters()
    {
        IEnumerable<ReorderRecommendation> query = _all;

        if (SelectedStatus != "전체")
        {
            var statusMap = new Dictionary<string, RecommendationStatus>
            {
                ["대기"] = RecommendationStatus.Pending,
                ["승인"] = RecommendationStatus.Approved,
                ["반려"] = RecommendationStatus.Rejected
            };
            query = query.Where(r => r.Status == statusMap[SelectedStatus]);
        }

        if (SelectedCategory != "전체")
            query = query.Where(r => r.CategoryCode == SelectedCategory);

        if (SelectedTier != "전체")
            query = query.Where(r => r.PopularityTier == SelectedTier);

        if (!string.IsNullOrWhiteSpace(SearchText))
            query = query.Where(r => r.SkuCode.Contains(SearchText, StringComparison.OrdinalIgnoreCase));

        query = SelectedSort switch
        {
            "최신순" => query.OrderByDescending(r => r.CreatedAt),
            "추천수량 많은순" => query.OrderByDescending(r => r.RecommendedQty),
            _ => query.OrderByDescending(r => r.RiskScore)
        };

        var filtered = query.ToList();

        TotalPages = Math.Max(1, (int)Math.Ceiling(filtered.Count / (double)PageSize));
        if (CurrentPage > TotalPages) CurrentPage = TotalPages;

        var pageSlice = filtered.Skip((CurrentPage - 1) * PageSize).Take(PageSize).ToList();

        PagedItems = new ObservableCollection<ReorderRecommendation>(pageSlice);
        IsEmpty = filtered.Count == 0;
        OnPropertyChanged(nameof(PageIndicatorText));
    }

    [RelayCommand]
    private void PrevPage()
    {
        if (CurrentPage > 1) { CurrentPage--; ApplyFilters(); }
    }

    [RelayCommand]
    private void NextPage()
    {
        if (CurrentPage < TotalPages) { CurrentPage++; ApplyFilters(); }
    }

    // ===== 상세 드로어 =====

    [RelayCommand]
    private void OpenDrawer(ReorderRecommendation item)
    {
        SelectedItem = item;
        RejectionReason = "";
        DrawerErrorText = "";
        IsDrawerOpen = true;
    }

    [RelayCommand]
    private void CloseDrawer()
    {
        IsDrawerOpen = false;
        SelectedItem = null;
    }

    [RelayCommand]
    private void Approve()
    {
        if (SelectedItem is null) return;
        SelectedItem.Status = RecommendationStatus.Approved;
        SelectedItem.DecidedAt = DateTime.Now;
        RecalcSummaryCards();
        ApplyFilters();
        CloseDrawer();
    }

    [RelayCommand]
    private void Reject()
    {
        if (SelectedItem is null) return;
        if (string.IsNullOrWhiteSpace(RejectionReason))
        {
            DrawerErrorText = "반려 사유를 입력해주세요.";
            return;
        }
        SelectedItem.Status = RecommendationStatus.Rejected;
        SelectedItem.DecidedAt = DateTime.Now;
        SelectedItem.RejectionReason = RejectionReason;
        RecalcSummaryCards();
        ApplyFilters();
        CloseDrawer();
    }
}