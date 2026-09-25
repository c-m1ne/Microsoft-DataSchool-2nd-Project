namespace FashionAiDashboard.Api.Models;

// 정책 질문(데이터조회 탭 우측 채팅) — Foundry 배포 모델(gpt-5.6-terra) 연동 옵션.
// 나경 결정(2026-09-24): AI Search 인덱스는 9/21 비용 정리로 삭제됐고, 정책 문서가
// 5개 안팎이라 검색 인덱스 없이 문서 요약을 시스템 프롬프트에 직접 넣는 방식으로
// 기존 Foundry 배포(gpt-5.6-terra)에서 그대로 처리한다.
//
// Endpoint: Foundry "모델 + 엔드포인트 → 모델 배포" 화면에서 gpt-5.6-terra 배포 클릭 후
// 나오는 "Target URI"(채팅 완료 호출용 전체 URL, api-version 쿼리 포함)를 그대로 넣는다.
// ApiKey: 같은 화면의 "Key"를 그대로 넣는다.
// 절대 appsettings.json에 실값을 적지 말 것 — Key Vault(PolicyChat--Endpoint /
// PolicyChat--ApiKey) 또는 App Service Configuration으로만 설정한다 (기존 PowerBi/Dataverse와 동일 컨벤션).
public class PolicyChatOptions
{
    public const string SectionName = "PolicyChat";

    public string Endpoint { get; set; } = "";
    public string ApiKey { get; set; } = "";
}
