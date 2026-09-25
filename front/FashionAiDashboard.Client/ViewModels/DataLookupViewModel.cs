using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FashionAiDashboard.Client.Models;
using FashionAiDashboard.Client.Services;

namespace FashionAiDashboard.Client.ViewModels;

// 2026-09-26: 데이터조회 탭 설계서(나경) 9절 반영 — 좌측 "숫자 질문 · 질문 칩"은
// 실제 LookupController(/api/lookup/questions·run)로 교체했다. 자연어 질의(/ask, 숫자 질문 쪽)는
// 아직 LLM Structured Output 연동 전이라 키워드 매핑으로 기존 칩에 대응시킨다.
// 정책 질문(우측 채팅)은 나경 결정(2026-09-24, Foundry gpt-5.6-terra + 프롬프트 내장 방식)에
// 따라 실제 /api/lookup/ask를 호출하도록 교체했다(Mock은 API 실패 시 폴백으로만 유지).
public partial class DataLookupViewModel : ObservableObject
{
    private readonly ILookupDataService _lookupService;
    private readonly IPolicyChatApiService _policyChatApiService;

    // ===== 좌측 "숫자 질문 · 질문 칩" 패널 =====
    [ObservableProperty] private ObservableCollection<LookupQuestion> questions = new();
    [ObservableProperty] private bool isLoadingQuestions;

    [ObservableProperty] private string? selectedQuestionId;
    [ObservableProperty] private string? selectedQuestionTitle;
    [ObservableProperty] private ObservableCollection<LookupResultRow> results = new();
    [ObservableProperty] private bool hasResults;
    [ObservableProperty] private bool isLoadingResults;
    [ObservableProperty] private string exportStatusText = "";
    [ObservableProperty] private string summaryMarkup = "";
    [ObservableProperty] private string warningText = "";
    [ObservableProperty] private string freeTextQuestion = "";

    public List<(string Label, double Value, string ValueText)> ResultBars { get; private set; } = new();

    public event Action? ResultsUpdated;
    public event Action? QuestionSelectionChanged;

    public DataLookupViewModel() : this(new LookupApiService(), new PolicyChatApiService()) { }

    public DataLookupViewModel(ILookupDataService lookupService, IPolicyChatApiService policyChatApiService)
    {
        _lookupService = lookupService;
        _policyChatApiService = policyChatApiService;
        _ = InitAsync();
    }

    private async Task InitAsync()
    {
        IsLoadingQuestions = true;
        var list = await _lookupService.GetQuestionsAsync();
        Questions = new ObservableCollection<LookupQuestion>(list);
        IsLoadingQuestions = false;

        if (Questions.Count > 0)
            await AskQuestionAsync(Questions[0]);

        SeedDemoChat();
    }

    [RelayCommand]
    private async Task AskQuestion(LookupQuestion question) => await AskQuestionAsync(question);

    private async Task AskQuestionAsync(LookupQuestion question)
    {
        IsLoadingResults = true;
        SelectedQuestionId = question.Id;
        SelectedQuestionTitle = question.Title;

        var result = await _lookupService.RunAsync(question.Id);
        var rows = result.Rows;

        Results = new ObservableCollection<LookupResultRow>(rows);
        HasResults = rows.Count > 0;
        WarningText = result.Warnings.Count > 0 ? string.Join(" · ", result.Warnings) : "";
        ExportStatusText = "";

        ResultBars = rows.Select(r => (r.Label, ParseNumeric(r.Value), r.Value)).ToList();
        SummaryMarkup = result.Summary ?? BuildSummary(question.Id, rows);
        IsLoadingResults = false;

        QuestionSelectionChanged?.Invoke();
        ResultsUpdated?.Invoke();
    }

    [RelayCommand]
    private async Task AskFreeTextQuestion()
    {
        var text = FreeTextQuestion?.Trim();
        if (string.IsNullOrEmpty(text)) return;

        // 실제 연동 전까지는 자연어 질문을 키워드로 기존 질문 칩에 매핑한다.
        // (설계서: 실제로는 LLM Structured Output으로 의도/기간을 분류 — 지금은 그 결과를 흉내만 낸다)
        var matched = text switch
        {
            var t when t.Contains("반품") => Questions.FirstOrDefault(q => q.Id == "returns_by_category"),
            var t when t.Contains("위험") || t.Contains("SKU") => Questions.FirstOrDefault(q => q.Id == "top5_risk_sku"),
            var t when t.Contains("채널") || t.Contains("매출") => Questions.FirstOrDefault(q => q.Id == "revenue_by_channel"),
            var t when t.Contains("티어") || t.Contains("인기도") => Questions.FirstOrDefault(q => q.Id == "avg_sales_by_tier"),
            _ => null
        };

        FreeTextQuestion = "";

        if (matched is null)
        {
            SelectedQuestionTitle = text;
            Results = new ObservableCollection<LookupResultRow>();
            HasResults = false;
            ResultBars = new();
            WarningText = "";
            SummaryMarkup = $"'{text}'에 답할 수 있는 데이터를 아직 찾지 못했습니다. 위 질문 칩 중 하나를 선택해 보세요. (임시 답변)";
            QuestionSelectionChanged?.Invoke();
            ResultsUpdated?.Invoke();
            return;
        }

        await AskQuestionAsync(matched);
    }

    [RelayCommand]
    private void ExportCsv()
    {
        // 실제 파일 저장은 플랫폼별 구현이 필요해서, 이번 스텝에서는 상태 메시지로 대체합니다.
        ExportStatusText = $"'{SelectedQuestionTitle}' 결과 {Results.Count}건을 CSV로 내보낼 준비가 되었습니다. (파일 저장 기능은 추후 추가 예정)";
    }

    private static double ParseNumeric(string valueText)
    {
        var digits = Regex.Match(valueText.Replace(",", ""), @"\d+(\.\d+)?");
        return digits.Success ? double.Parse(digits.Value) : 0;
    }

    // 백엔드가 아직 summary를 안 주면(LLM 미연동) 화면에서 간단히 대신 만든다.
    private static string BuildSummary(string questionId, List<LookupResultRow> rows)
    {
        if (rows.Count == 0) return "결과가 없습니다.";
        var ranked = rows.OrderByDescending(r => ParseNumeric(r.Value)).ToList();

        return questionId switch
        {
            "returns_by_category" => ranked.Count >= 3
                ? $"이번 주 반품이 가장 많은 카테고리는 **{ranked[0].Label}({ranked[0].Value})**이며, 다음으로 **{ranked[1].Label}({ranked[1].Value})**, **{ranked[2].Label}({ranked[2].Value})** 순입니다."
                : $"이번 주 반품이 가장 많은 카테고리는 **{ranked[0].Label}({ranked[0].Value})**입니다.",

            "top5_risk_sku" =>
                $"가장 위험한 SKU는 **{ranked[0].Label}({ranked[0].Value})**이며, 상위 5개 SKU는 재발주 검토가 필요합니다.",

            "revenue_by_channel" =>
                $"이번 달 매출이 가장 높은 채널은 **{ranked[0].Label}({ranked[0].Value})**입니다.",

            "avg_sales_by_tier" =>
                $"평균 판매량이 가장 높은 티어는 **{ranked[0].Label}({ranked[0].Value})**입니다.",

            _ => ""
        };
    }

    // ===== 우측 "정책 질문·채팅" 패널 — Foundry(gpt-5.6-terra) 연동 =====
    [ObservableProperty] private ObservableCollection<PolicyChatMessage> chatMessages = new();
    [ObservableProperty] private string chatInputText = "";
    [ObservableProperty] private bool isChatWaitingForAnswer;

    public event Action? ChatMessageAdded;

    private void SeedDemoChat()
    {
        ChatMessages.Add(new PolicyChatMessage { IsUser = true, Text = "체형스펙수정 반려 기준이 뭐였지?" });
        ChatMessages.Add(new PolicyChatMessage { IsUser = false, Text = MockDataService.GetPolicyAnswer("체형스펙수정 반려 기준") });
    }

    [RelayCommand]
    private async Task SendChatMessage()
    {
        var text = ChatInputText?.Trim();
        if (string.IsNullOrEmpty(text) || IsChatWaitingForAnswer) return;
        ChatInputText = "";

        // 질문을 보내기 전(마지막 메시지가 이 질문이 되기 전)의 대화 맥락을 그대로 넘겨서
        // "top10으로 바꿔줘" 같은 이어지는 질문에도 백엔드가 맥락을 참고할 수 있게 한다.
        var historyForRequest = ChatMessages.ToList();

        ChatMessages.Add(new PolicyChatMessage { IsUser = true, Text = text });
        ChatMessageAdded?.Invoke();

        IsChatWaitingForAnswer = true;
        var answer = await _policyChatApiService.AskAsync(text, historyForRequest);
        IsChatWaitingForAnswer = false;

        ChatMessages.Add(new PolicyChatMessage
        {
            IsUser = false,
            Text = answer ?? "정책 답변을 가져오지 못했어요 — 잠시 후 다시 시도해 주세요."
        });
        ChatMessageAdded?.Invoke();
    }
}
