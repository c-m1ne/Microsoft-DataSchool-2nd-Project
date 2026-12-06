<!-- 2026-12-05(토) [GitHub에서 2차 프로젝트를 소개하려고] 3차 프로젝트 README와 같은 구성으로 README 추가, 2026-12-06(일) [README에서 포트폴리오 덱도 보게 하려고] PDF 링크 추가, 2026-12-06(일) [GitHub에서는 PDF 안의 시연 영상이 재생되지 않아서] 영상 포함 PPTX 다운로드 링크 추가, 2026-12-06(일) [최종 PPTX 하나로 맞추려고] PDF 링크와 파일 제거, 2026-12-06(일) [PDF도 최신으로 보게 하려고] 최종 29장 PDF로 다시 추가, 2026-12-06(일) [홈 화면에 Power BI 개체가 더 보이게] 홈 스크린샷 교체 -->
<div align="center">

# Solar for Microsoft - Azure Databricks와 Dataverse를 활용한 수요예측 기반 재발주 협업 앱

<img src="docs/assets/award.svg" alt="Microsoft Data School 5기 2차 프로젝트 최우수상" width="580">

Microsoft Data School 5기 5팀 · 2026.09.11 – 09.28

[포트폴리오 보기 (PDF)](docs/Solar_for_Microsoft_포트폴리오_최민.pdf)

[포트폴리오 다운로드 (PPTX, 시연 영상 포함)](docs/Solar_for_Microsoft_포트폴리오_영상포함_최민.pptx?raw=true)

<sub>GitHub와 PDF에서는 시연 영상을 재생할 수 없어요. 영상은 PPTX를 내려받아 슬라이드 쇼로 확인해 주세요.</sub>

<img src="docs/assets/intro.gif" alt="Solar for Microsoft 앱 시작 화면, 로고가 돌며 로딩한 뒤 Solar for Microsoft 글자가 타이핑되는 모습" width="720">

<sub><a href="docs/assets/intro.mp4">영상으로 보기 (MP4)</a></sub>

</div>

재고는 SAP에, 판매는 매출 시스템에, 발주 판단은 부서별 엑셀에 흩어져 있어 발주 하나에 며칠씩 걸리고, 그 사이 인기 상품은 품절되고 잘못 예상한 발주는 악성 재고가 되는 문제에서 출발했습니다.<br>
ERP를 뜯어내지 않아야 병행 검증이 가능하다고 판단해, SAP는 그대로 두고 Azure Databricks가 재고 위험을 예측해 먼저 알리고, 승인은 Teams 카드 클릭 한 번으로 끝나게 했습니다.<br>
판정 결과와 승인 상태는 Dataverse에 쌓이고, .NET MAUI 앱(웹, iOS, Mac)에서 승인 이력과 매출, 재고를 바로 확인할 수 있습니다.

## 팀과 역할

2명이 함께 진행했습니다.

| 이름 | 역할 | 맡은 일 |
|---|---|---|
| 이나경 | PM | 가상 데이터 생성, Dataverse 스키마, Power Automate 승인 흐름, Teams 카드 |
| 최민 | 테크 리드 | Azure Databricks 위험재고 판정 Job, M2+ 수요예측과 재학습, .NET MAUI 앱, ASP.NET Core API, Power BI 임베드, 실시간 데이터 시뮬레이터 |

## UI 프리뷰

Databricks가 올린 재발주 추천을 승인하고, 결과를 확인하는 화면입니다.

<table>
<tr>
<td colspan="2" align="center"><img src="docs/assets/screens/web-home.jpg" alt="홈 대시보드를 아래로 스크롤한 화면, 달력과 히트맵과 매장별 매출 지도, KPI 카드, 반품 현황, 매출액, 최근 14일 매출 추이, 카테고리별 재고"><br><sub><b>홈</b><br>달력, 시간대별 주문 히트맵, 매장별 매출 지도, KPI 카드, 반품 현황, 매출액, 14일 매출 추이, 카테고리별 재고를 한 화면에 두었습니다. 모두 Power BI 시각적 개체를 하나씩 임베드했습니다.</sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/assets/screens/web-collab-hub.jpg" alt="협업 허브 승인 대기 목록"><br><sub><b>협업 허브</b><br>Databricks가 올린 재발주 추천이 승인 대기로 쌓입니다. 승인과 반려는 Teams 카드에서 합니다.</sub></td>
<td width="50%"><img src="docs/assets/screens/web-data-lookup.jpg" alt="데이터 조회와 정책 질문 채팅 화면"><br><sub><b>데이터 조회</b><br>숫자 질문은 검증된 SQL로 답하고 차트로 보여줍니다. 정책 질문은 AI Foundry가 문서를 근거로 답합니다.</sub></td>
</tr>
<tr>
<td colspan="2" align="center"><img src="docs/assets/screens/web-approval-history.jpg" alt="승인이력 화면, Dataverse에 쌓인 재발주 추천과 상태"><br><sub><b>승인이력</b><br>Dataverse에 쌓인 추천과 승인, 반려 상태를 SKU별로 봅니다.</sub></td>
</tr>
</table>

iOS 앱은 같은 기능을 폰 세로 화면에 맞게 다시 배치했습니다.

<table>
<tr>
<td width="25%"><img src="docs/assets/screens/ios-home.jpg" alt="iOS 홈 화면"><br><sub><b>홈</b></sub></td>
<td width="25%"><img src="docs/assets/screens/ios-collab-hub.jpg" alt="iOS 협업 허브 화면"><br><sub><b>협업 허브</b></sub></td>
<td width="25%"><img src="docs/assets/screens/ios-data-lookup.jpg" alt="iOS 데이터 조회 화면"><br><sub><b>데이터 조회</b></sub></td>
<td width="25%"><img src="docs/assets/screens/ios-policy-chat.jpg" alt="iOS 정책 질문 채팅 화면"><br><sub><b>정책 질문</b></sub></td>
</tr>
</table>

## 워크플로

![Solar for Microsoft 워크플로](docs/assets/workflow.png)

학습, 판정, 승인, 확인 네 단계로 나눴습니다.

- 2024년 3월부터 8월 20일까지 주문 데이터로 학습하고, 8/21~9/20은 정답지로 숨겨 두었습니다.
- 운영 데이터는 9/21부터 매일 00:10에 쌓이고, 제가 만든 실시간 데이터 시뮬레이터가 주문, 반품, 재고 이벤트를 더합니다.
- 승인 단계(Power Automate, Teams 카드)는 PM이 만들었습니다.

## Azure Databricks 수요예측

![M2+ 모델 정답지 검증 결과](docs/assets/m2plus-validation.png)

기존 예측수요가 고정 공식(M0)인 것을 보고, Holt-Winters에 분기 계획과 최근 90일 SKU 비중을 더한 M2+ 모델을 만들었습니다.

- 숨겨 둔 정답지 31일로 같은 기간을 비교했을 때 주간 MAPE가 M0 11.4%에서 M2+ 4.7%로 내려갔고, 80% 예측 구간 적중률은 84%였습니다.
- 재학습과 위험재고 판정을 하나의 Job으로 연결하고, 학습 기록은 MLflow에 남겼습니다.
- 9/28 판정 Job은 50개 SKU를 판정했고, 예측수요 합계는 22,240에서 20,929로 바뀌었습니다. 모두 같던 예측이 SKU별로 갈라져, 잘 팔리는 사이즈는 늘고 끝 사이즈는 줄었습니다.

## 아키텍처

![Solar for Microsoft 아키텍처](docs/assets/architecture.png)

- 앱, 서버, 데이터 세 줄로 나눴습니다. 앱은 API만 부르고 Dataverse와 DB 권한은 갖지 않게 했습니다.
- 로그인은 Microsoft Entra ID와 MSAL로 하고, 같은 조직 계정만 들어오게 했습니다.
- 처음에는 Azure SQL의 데이터를 Databricks로 가져오려 했지만 연결이 되지 않았고, 매일 전체를 읽는 데이터라 복사 단계가 필요 없다고 판단해 Job이 Blob의 CSV를 직접 읽게 했습니다.
- Databricks Job은 Entra 앱의 Client Credentials로 Dataverse에 씁니다. 클러스터는 켜 둔 채 크레딧을 쓰는 위험을 보고 자동 종료를 켰습니다.
- Power BI는 리포트 전체 대신 시각적 개체 단위로 임베드해 앱 화면에 맞춰 배치했고, 날짜 필터 하나를 JS API로 모든 개체에 동시에 적용했습니다.<br>
  WebView가 파일을 바로 열면 그리지 않아, 앱 안에 로컬 HTTP 서버(127.0.0.1)를 띄워 HTML을 내려 주게 했습니다.
- API는 GitHub Actions로 App Service에 배포하고, 실시간 시뮬레이터는 Azure SQL에 바로 씁니다.

## 폴더 구조

```text
.
├─ front/FashionAiDashboard.Client/   .NET MAUI 앱 (Mac Catalyst, iOS)
│  ├─ Views/                          홈, 협업 허브, 승인이력, 예측대조, 데이터 조회, 설정, 로그인
│  └─ Services/                       API 호출, Power BI 임베드
├─ backend/FashionAiDashboard.Api/    ASP.NET Core (.NET 10) API
│  ├─ Controllers/                    Auth, Chat, Dataverse, Forecast, Lookup, PowerBi, Reorder
│  └─ Services/
├─ tools/
│  ├─ RealtimeDataSimulator/          실시간 데이터 시뮬레이터 (WPF)
│  └─ RealtimeDataSimulator.Maui/     실시간 데이터 시뮬레이터 (Mac Catalyst)
├─ scripts/                           Mac 앱 빌드, 코드사이닝 수정, 실행
├─ docs/                              App Service 배포 체크리스트, README 화면
└─ .github/workflows/                 API를 App Service에 배포
```

Databricks Job과 노트북은 이 레포에 들어 있지 않고 Databricks 작업 영역에 있습니다.

## 실행 방법

준비물: .NET 10 SDK, Mac 앱과 iOS 시뮬레이터는 Xcode

**서버**

```bash
cd backend/FashionAiDashboard.Api
dotnet run          # http://localhost:5110
```

연결 문자열과 Entra ID, Power BI 값은 `dotnet user-secrets`로 넣습니다. 배포 환경의 설정 이름은 [`docs/deployment-checklist.md`](docs/deployment-checklist.md)에 있습니다.

**Mac 앱**

```bash
./scripts/rebuild-and-run.sh     # Release 빌드 → 코드사이닝 수정 → 실행
```

API 주소는 `AuthConfig.ApiBaseUrl`에서 바꿉니다.

**실시간 데이터 시뮬레이터 (Mac)**

```bash
export FASHIONAI_DB_CONNECTION="<Azure SQL 연결 문자열>"
cd tools/RealtimeDataSimulator.Maui
dotnet run -f net10.0-maccatalyst
```

## 아쉬운 점

- Databricks Job이 Dataverse를 직접 불러, 한쪽이 바뀌면 다른 쪽도 고쳐야 합니다. 다음에는 Service Bus로 둘 사이를 끊겠습니다.
- 학습용 Blob과 조회용 Azure SQL에 같은 데이터가 있어 두 번 관리했습니다.
- 운영 데이터 생성기와 실시간 시뮬레이터가 따로 돌아 충돌했습니다.
- 판정은 Job이 돌 때만 하므로, 그 사이 바뀐 재고는 다음 실행을 기다립니다.
- 비밀값을 Key Vault와 Managed Identity로 옮기는 일은 끝내지 못했습니다.
