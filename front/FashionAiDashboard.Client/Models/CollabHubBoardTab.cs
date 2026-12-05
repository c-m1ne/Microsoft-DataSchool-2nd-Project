namespace FashionAiDashboard.Client.Models;

// 협업 허브 가운데 패널의 탭 상태. '공지사항'은 아직 내용이 없어 탭 전환 대상에서 제외했고
// (기존 정적 라벨 그대로 유지), '파일' 탭 자리를 '승인 대기'로 교체해 Teams로 나간 위험재고
// 재발주 승인 요청을 앱 안에서도 바로 훑어볼 수 있게 했다 (2026-09-28).
public enum CollabHubBoardTab
{
    Posts,
    PendingApproval,
}
