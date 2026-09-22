using System.Text.Json.Serialization;

namespace FashionAiDashboard.Api.Models;

// Dataverse ReorderRecommendation 테이블의 status(선택/옵션셋) 컬럼과 1:1로 매칭되는 값.
// make.powerapps.com > 테이블 > ReorderRecommendation > 열 > status 컬럼 속성 화면에서
// 직접 확인한 실제 정수값 (2026-09-17 확인). 데이터팀의 "그런 것 같다"는 답변이 아니라
// Dataverse 컬럼 정의 자체에서 확인한 값이므로 그대로 사용해도 된다.
//
// JsonConverter(JsonStringEnumConverter) 적용 이유: 기본 System.Text.Json 직렬화는 enum을
// 밑에 깔린 정수(941380001 등)로 그대로 내보내는데, 옵션셋 원본값을 프론트까지 노출할 필요가
// 없고 프론트의 기존 SQL 기반 상태값도 "Pending"/"Approved"/"Rejected" 문자열 컨벤션을 쓰고
// 있어서 통일한다.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ReorderStatus
{
    Pending = 941380000,
    Approved = 941380001,
    Rejected = 941380002,
}
