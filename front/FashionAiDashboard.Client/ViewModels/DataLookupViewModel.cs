using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FashionAiDashboard.Client.Models;
using FashionAiDashboard.Client.Services;

namespace FashionAiDashboard.Client.ViewModels;

public partial class DataLookupViewModel : ObservableObject
{
    public List<LookupQuestion> Questions { get; } = new()
    {
        new() { Id = "returns_by_category", Title = "이번 주 반품 많은 카테고리는?" },
        new() { Id = "top5_risk_sku", Title = "가장 위험한 SKU 5개는?" },
        new() { Id = "revenue_by_channel", Title = "이번 달 채널별 매출은?" },
        new() { Id = "avg_sales_by_tier", Title = "인기도 티어별 평균 판매량은?" }
    };

    [ObservableProperty] private string? selectedQuestionTitle;
    [ObservableProperty] private ObservableCollection<LookupResultRow> results = new();
    [ObservableProperty] private bool hasResults;
    [ObservableProperty] private string exportStatusText = "";

    [RelayCommand]
    private void AskQuestion(LookupQuestion question)
    {
        SelectedQuestionTitle = question.Title;
        var rows = MockDataService.RunLookupQuery(question.Id);
        Results = new ObservableCollection<LookupResultRow>(rows);
        HasResults = rows.Count > 0;
        ExportStatusText = "";
    }

    [RelayCommand]
    private void ExportCsv()
    {
        // 실제 파일 저장은 플랫폼별 구현이 필요해서, 이번 스텝에서는 상태 메시지로 대체합니다.
        // (다음에 실제 CSV 저장 기능을 넣을 때 이 메서드만 교체하면 됩니다.)
        ExportStatusText = $"'{SelectedQuestionTitle}' 결과 {Results.Count}건을 CSV로 내보낼 준비가 되었습니다. (파일 저장 기능은 추후 추가 예정)";
    }
}