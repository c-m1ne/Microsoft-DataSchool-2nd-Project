namespace FashionAiDashboard.Client.Models;

public class LookupResultRow
{
    public string Label { get; set; } = "";
    public string Value { get; set; } = "";
}

public class LookupQuestion
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
}

// 2026-09-25: 데이터조회 탭 설계서(나경)의 우측 "정책 질문·채팅" 패널용 채팅 메시지.
// 좌측 패널의 숫자 조회(LookupResultRow)와는 별개 — 이쪽은 문장형 정책 Q&A.
// 기존 CollabModels.cs의 ChatMessage(직원 1:1 메시지)와 이름이 겹치지 않도록 PolicyChatMessage로 명명.
public class PolicyChatMessage
{
    public string Text { get; set; } = "";
    public bool IsUser { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.Now;
}
