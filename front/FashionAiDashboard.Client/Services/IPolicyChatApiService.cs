using FashionAiDashboard.Client.Models;

namespace FashionAiDashboard.Client.Services;

// 정책 질문(데이터조회 탭 우측 채팅) — 백엔드 /api/lookup/ask(Foundry gpt-5.6-terra) 호출.
public interface IPolicyChatApiService
{
    // 실패 시 null을 반환한다 — 호출부(ViewModel)가 기존 관례대로 화면에 안내 메시지를 채운다.
    Task<string?> AskAsync(string question, IEnumerable<PolicyChatMessage> history);
}
