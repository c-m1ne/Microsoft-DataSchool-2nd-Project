using System.Text.Json.Serialization;

namespace FashionAiDashboard.Api.Models;

// Dataverse CollabHubPost 테이블의 cr65a_posttype(선택/옵션셋) 컬럼과 1:1로 매칭되는 값.
// make.powerapps.com > 테이블 > CollabHubPost > 열 > PostType 컬럼 생성 시 직접 지정한 값
// (2026-09-18 확인). ReorderStatus와 마찬가지로 실제 화면에서 확인한 값만 사용한다.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CollabHubPostType
{
    Approved = 941380000,
    Rejected = 941380001,
}
