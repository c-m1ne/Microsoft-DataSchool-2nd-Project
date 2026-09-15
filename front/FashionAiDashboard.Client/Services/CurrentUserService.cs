using FashionAiDashboard.Client.Models;

namespace FashionAiDashboard.Client.Services;

// 로그인한 사용자 정보를 앱 전역에서 참조하기 위한 간단한 저장소
// 다음 스텝(역할별 사이드바 필터링)에서 이 값을 사용할 예정
public static class CurrentUserService
{
    public static UserAccount? Current { get; set; }
}