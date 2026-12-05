using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FashionAiDashboard.Client.Models;
using FashionAiDashboard.Client.Services;

namespace FashionAiDashboard.Client.ViewModels;

// 2026-09-18: 데이터 소스를 Azure SQL(/api/reorder) -> Dataverse(/api/dataverse/reorder-recommendations)로 교체.
//
// 승인/반려는 Teams 카드 + Power Automate(나경님 자동화)가 Dataverse ReorderRecommendation
// 레코드를 직접 업데이트하는 구조로 확정됐다. 즉 의사결정 자체는 이미 Teams에서 끝나 있고,
// 우리 앱은 그 결과를 조회만 하면 된다 — 그래서 이 화면엔 승인/반려 버튼이 없다.
// (실제로 우리 쪽 Dataverse 서비스 주체는 읽기 전용 권한만 있어서, 버튼을 만들어도 동작 못 함.)
//
// 스타일명/카테고리/색상/사이즈/인기도 같은 필드는 Dataverse 스키마엔 없는 SQL 전용 필드라
// 관련 필터(카테고리/인기도)도 함께 제거했다.
public partial class ApprovalHistoryViewModel : ObservableObject
{
    private const int PageSize = 20;
    private const double MaxReasonableProcessingHours = 24 * 30; // 30일 — 이보다 길면 이상치(시드/테스트 데이터)로 간주
    private readonly IDataverseReorderService _dataService;
    private List<DataverseReorderRecommendation> _all = new();

    // ===== 요약카드 4개 =====
    [ObservableProperty] private int pendingCount;
    [ObservableProperty] private int todayApprovedCount;
    [ObservableProperty] private string rejectionRateText = "0.0%";
    [ObservableProperty] private string avgProcessingTimeText = "0.0시간";

    // ===== 필터 옵션 =====
    public List<string> StatusOptions { get; } = new() { "전체", "대기", "승인", "반려" };
    public List<string> SortOptions { get; } = new() { "위험도 높은순", "최신순", "추천수량 많은순" };

    [ObservableProperty] private string selectedStatus = "전체";
    [ObservableProperty] private string selectedSort = "위험도 높은순";
    [ObservableProperty] private string searchText = "";
    [ObservableProperty] private int currentPage = 1;
    [ObservableProperty] private int totalPages = 1;
    [ObservableProperty] private bool isEmpty;
    [ObservableProperty] private bool isLoading;
    [ObservableProperty] private ObservableCollection<DataverseReorderRecommendation> pagedItems = new();

    // ===== 상세 드로어 (조회 전용) =====
    [ObservableProperty] private bool isDrawerOpen;
    [ObservableProperty] private DataverseReorderRecommendation? selectedItem;

    public string PageIndicatorText => $"{CurrentPage} / {TotalPages} 페이지";

    public ApprovalHistoryViewModel() : this(new DataverseReorderApiService()) { }

    public ApprovalHistoryViewModel(IDataverseReorderService dataService)
    {
        _dataService = dataService;
        _ = LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        IsLoading = true;
        _all = await _dataService.GetReorderRecommendationsAsync();
        RecalcSummaryCards();
        ApplyFilters();
        IsLoading = false;
    }

    // 화면을 열 때마다 자동으로도 최신 상태를 받아오지만(생성자), Teams에서 방금 처리한 결과를
    // 바로 보고 싶을 때를 위해 수동 새로고침도 제공한다 — Dataverse는 우리가 조회할 때만
    // 최신 상태를 알려주는 pull 구조라 push 알림은 없다.
    [RelayCommand]
    private async Task Refresh() => await LoadDataAsync();

    private void RecalcSummaryCards()
    {
        PendingCount = _all.Count(r => r.Status == RecommendationStatus.Pending);

        TodayApprovedCount = _all.Count(r =>
            r.Status == RecommendationStatus.Approved &&
            r.ResolvedAt?.Date == DateTime.Today);

        var approved = _all.Count(r => r.Status == RecommendationStatus.Approved);
        var rejected = _all.Count(r => r.Status == RecommendationStatus.Rejected);
        var rejectionRate = (approved + rejected) == 0 ? 0 : (double)rejected / (approved + rejected) * 100;
        RejectionRateText = $"{rejectionRate:F1}%";

        // 평균 처리시간(생성~해결) 계산. Dataverse에 남아있는 초기 시드/테스트 레코드 중
        // CreatedAt이 비정상적으로 오래된 건(예: 실제 운영 시작 전에 만들어진 샘플 데이터)이
        // 섞여 있으면 단 한 건만으로도 평균이 "39855.1시간" 같은 터무니없는 값으로 튀어버린다
        // (승인/반려 건수가 적은 개발/테스트 환경일수록 이런 이상치 하나의 영향이 더 커진다).
        // Teams 승인 프로세스는 보통 며칠 내로 끝나므로, 생성~해결 간격이 음수(데이터 오류)이거나
        // MaxReasonableProcessingHours(30일)를 넘는 건 정상적인 처리시간이 아닌 이상치로 보고
        // 평균 계산에서 제외한다.
        var decidedHours = _all
            .Where(r => r.ResolvedAt.HasValue && r.CreatedAt.HasValue)
            .Select(r => (r.ResolvedAt!.Value - r.CreatedAt!.Value).TotalHours)
            .Where(hours => hours >= 0 && hours <= MaxReasonableProcessingHours)
            .ToList();
        var avgHours = decidedHours.Count == 0 ? 0 : decidedHours.Average();
        AvgProcessingTimeText = $"{avgHours:F1}시간";
    }

    partial void OnSelectedStatusChanged(string value) => ResetPageAndApply();
    partial void OnSelectedSortChanged(string value) => ResetPageAndApply();
    partial void OnSearchTextChanged(string value) => ResetPageAndApply();

    private void ResetPageAndApply()
    {
        CurrentPage = 1;
        ApplyFilters();
    }

    private void ApplyFilters()
    {
        IEnumerable<DataverseReorderRecommendation> query = _all;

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

        if (!string.IsNullOrWhiteSpace(SearchText))
            query = query.Where(r => r.SkuCode.Contains(SearchText, StringComparison.OrdinalIgnoreCase));

        query = SelectedSort switch
        {
            "최신순" => query.OrderByDescending(r => r.CreatedAt),
            "추천수량 많은순" => query.OrderByDescending(r => r.RecommendedQty ?? 0),
            _ => query.OrderByDescending(r => r.RiskScore ?? 0)
        };

        var filtered = query.ToList();

        TotalPages = Math.Max(1, (int)Math.Ceiling(filtered.Count / (double)PageSize));
        if (CurrentPage > TotalPages) CurrentPage = TotalPages;

        var pageSlice = filtered.Skip((CurrentPage - 1) * PageSize).Take(PageSize).ToList();

        PagedItems = new ObservableCollection<DataverseReorderRecommendation>(pageSlice);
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

    // ===== 상세 드로어 (조회 전용 — 승인/반려는 Teams 카드에서 이미 처리됨) =====

    [RelayCommand]
    private void OpenDrawer(DataverseReorderRecommendation item)
    {
        SelectedItem = item;
        IsDrawerOpen = true;
    }

    [RelayCommand]
    private void CloseDrawer()
    {
        IsDrawerOpen = false;
        SelectedItem = null;
    }
}
