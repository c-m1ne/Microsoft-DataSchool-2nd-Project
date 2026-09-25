namespace FashionAiDashboard.Api.Models.Lookup;

// 데이터조회 탭 설계서 7절 API 응답 그대로. summary/summaryVerified/sources/clarify는
// LLM 연동(설계서 5·6절, 최민 담당 9/27 이후 항목) 전까지는 항상 비워 둔다 —
// 설계서 "완료 기준": LLM이 꺼져 있어도 칩 조회는 동작해야 한다.
public class LookupQuestionDto
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
}

public record LookupRunRequestDto(string QuestionId, string? Period);

public class LookupRowDto
{
    public string Label { get; set; } = "";
    public List<string> Values { get; set; } = new();
}

public class LookupResponseDto
{
    public string Type { get; set; } = "data"; // data | clarify | policy | unsupported
    public string QuestionId { get; set; } = "";
    public string Title { get; set; } = "";
    public string? RangeFrom { get; set; }
    public string? RangeTo { get; set; }
    public List<string> Columns { get; set; } = new();
    public List<LookupRowDto> Rows { get; set; } = new();
    public string? Summary { get; set; }
    public bool SummaryVerified { get; set; }
    public List<string> Sources { get; set; } = new();
    public string? Clarify { get; set; }
    public List<string> Warnings { get; set; } = new();
}

// 정책 질문(우측 채팅) — Foundry 연동. 이름은 전부 배제하고 직급/역할명만 쓴다
// (사용자 지시, 2026-09-26: 향후 로그인 아이디 추가 대비).
public record PolicyChatTurnDto(bool IsUser, string Text);

public record PolicyAskRequestDto(string Question, List<PolicyChatTurnDto>? History);

public class PolicyAskResponseDto
{
    public string Answer { get; set; } = "";
    public List<string> Sources { get; set; } = new();
}
