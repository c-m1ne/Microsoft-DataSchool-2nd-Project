using FashionAiDashboard.Api.Models.Auth;

namespace FashionAiDashboard.Api.Services;

public interface IUserDirectoryService
{
    // 로그인 성공 + 유효한 앱 역할 확인 시마다 호출 — 이미 있으면 최신 정보로 갱신(upsert)만 한다.
    Task UpsertAsync(string objectId, string displayName, string email, string role);

    // 사람 선택 드롭다운 등에서 쓸, 지금까지 실제로 로그인한 적 있는 전체 계정 목록.
    Task<List<RegisteredUserDto>> GetAllAsync();
}
