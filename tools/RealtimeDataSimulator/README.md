# 실시간 데이터 시뮬레이터 (RealtimeDataSimulator)

FashionAiDashboard의 실제 데이터가 8월 20일자로 멈춰 있는 문제를 보완하기 위한 도구.
Azure SQL(`nqnqdb`)에 직접 연결해서 그럴듯한 주문/반품/재고 이벤트를 실시간으로 만들어 넣고,
그 결과를 화면에서 바로 확인할 수 있게 해준다.

**Windows 전용**: WPF 앱이라 macOS에서는 빌드가 안 된다. MAUI Windows exe와 마찬가지로
Windows PC에서 `dotnet build` / `dotnet run`으로 실행해야 한다.

## 실행 전 준비

1. `appsettings.Sample.json`을 복사해서 같은 폴더에 `appsettings.Local.json`으로 저장한다.
2. backend 폴더에서 `dotnet user-secrets list`로 확인한 `ConnectionStrings:FashionAiDb` 값을
   `appsettings.Local.json`의 `ConnectionStrings:FashionAiDb`에 그대로 채워 넣는다.
3. `dotnet run --project tools/RealtimeDataSimulator`

## 어떤 데이터를 실시간으로 만드는가

기준 데이터(고객/상품/SKU/채널/매장/공장)는 이미 있는 것을 그대로 재사용하고, 아래 4가지
"이벤트 유형"만 실시간으로 새로 만든다. 버튼을 누르거나 스트리밍 타이머가 돌 때마다
아래 확률로 이벤트 하나를 고른다.

| 이벤트 | 확률 | 건드리는 테이블 |
|---|---|---|
| 신규 주문 | 65% | `orders`, `order_item`, `inventory`(차감), `inventory_ledger`(SALE) |
| 반품 접수 | 15% | `return_request`, `inventory`(반품대기 증가), `inventory_ledger`(RETURN_PENDING) |
| 재고 조정(불량 발견) | 10% | `inventory`(불량 증가/가용 차감), `inventory_ledger`(DEFECTIVE_FOUND) |
| 발주 → 입고 | 10% | `purchase_order`, `po_item`, `inventory`(입고 증가), `inventory_ledger`(RESTOCK) |

카테고리 분포(상의 29.5%, 아우터 26.63%, 하의 23.85%, 컬러베이직 16.29%, 원피스 2.55%,
액세서리 나머지)와 반품 사유 분포(사이즈 안맞음 40% > 단순변심 25% > 색상/이미지 상이 15%
> 불량/하자 10% > 쇼룸 재구매 10%)는 실제 홈 대시보드에서 확인된 실측 비중을 그대로
표본 가중치로 재사용했다 — 완전 무작위보다 실제 데이터 분포에 가깝게 만들기 위함이다.

## 파이프라인 구조

```mermaid
flowchart LR
    A[RealtimeDataSimulator\nWPF 앱] -->|Microsoft.Data.SqlClient\n직접 INSERT/UPDATE| B[(Azure SQL\nnqnqdb, dbo 스키마)]
    B --> C[Power BI\nSolar-Home-041]
    B --> D[FashionAiDashboard.Api\n백엔드]
    C --> E[MAUI 홈 대시보드\nPower BI 임베드]
    D --> F[MAUI 앱\n예측대조/RAG 탭 등]
```

- 이 도구는 **DB에만 직접 쓴다.** Power BI나 백엔드 API를 거치지 않는다 — 마치 실제
  주문 시스템이 DB에 데이터를 쌓는 것과 같은 위치에 있다고 보면 된다.
- Power BI 쪽이 **DirectQuery**면 새로고침 없이 거의 즉시 반영되고, **가져오기(Import)**
  모드로 예약 새로고침을 쓰고 있다면 그 새로고침 주기가 돌기 전까지는 화면에 안 보인다 —
  "실시간"이 실제로 눈에 보이길 원하면 Power BI 데이터셋 새로고침 주기를 확인해야 한다.
- 백엔드(`FashionAiDashboard.Api`)는 지금 이 도구가 만드는 이벤트를 구독하지 않는다.
  나중에 실시간 알림/웹소켓 같은 게 필요해지면, 이 도구 대신 Azure SQL의 Change Data
  Capture나 백엔드 폴링으로 갈아타는 걸 권장한다 — 이 도구는 어디까지나 "데이터를
  최신 상태로 유지하는 시뮬레이터"이지 실시간 이벤트 스트리밍 인프라는 아니다.

## 스키마 관련 주의사항

`orders` / `order_item` / `product` / `sku` / `inventory` 5개 테이블의 컬럼명은 backend의
`Models/Reorder/OperationalEntities.cs`에 EF로 매핑되어 있어 확인된 값을 그대로 썼다.
나머지 테이블(`customer`, `channel`, `store`, `factory`, `return_request`,
`inventory_ledger`, `purchase_order`, `po_item`)의 컬럼명은 Power BI 모델 뷰 화면에서
읽어 확인한 값이라, 실제 DB 컬럼명과 한 글자라도 다르면 실행 중 `SqlException`이 난다.
그 경우 `Services/RealtimeDataGenerator.cs`의 해당 SQL 문자열만 고치면 되고, 로직 구조
자체는 안 건드려도 된다.
