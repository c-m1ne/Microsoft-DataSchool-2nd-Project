# FashionAiDashboard — Claude Code 작업 브리핑

이 파일은 Claude(Cowork 채팅)와의 대화 내용을 요약한 것입니다. Claude Code는 이 대화를 볼 수 없으므로,
아래 내용을 먼저 읽고 작업을 시작하세요.

## 프로젝트 개요

- 패션 재고/매출 대시보드: MAUI(Mac Catalyst) 클라이언트 + ASP.NET Core 백엔드 + Azure SQL + Power BI + Azure AI Foundry
- 개발자(사용자): C#/Azure 개발자, 설명은 항상 간단하게. 프로젝트 문서 정리 시 나무위키 스타일 선호.
- 저장소: https://github.com/choimin0122-png/Microsoft-Project-Solar-for-Microsoft.git (branch: main)
- 클라이언트 프로젝트 경로: `front/FashionAiDashboard.Client/`

## 현재 상태 (중요)

- **Mac Catalyst 앱은 완성 단계.** 사용자가 홈 대시보드 디자인/레이아웃에 최종 만족함 (핑크~보라 그라데이션 히트맵,
  KPI 카드, 매장 지도, 캘린더 등). 이 Mac 레이아웃을 망가뜨리지 말 것.
- **지금 할 일: iPhone 14 Pro에서 테스트 가능한 iOS 버전 만들기.**
  - 단순히 기존 웹뷰/데스크톱 레이아웃을 폰 화면에 욱여넣는 게 아니라, 폰 해상도/세로 화면에 맞는
    전용 모바일 레이아웃으로 다시 배치해야 함 (사용자가 명시적으로 요청).
  - 대상 화면 전체(홈, 협업 허브, 승인이력, 예측대조, 데이터 조회) 한 번에 모바일 레이아웃 설계.
  - 테스트는 1단계: iOS 시뮬레이터 (Apple Developer 계정 불필요) → 2단계(시간 되면): 실제 아이폰 14 Pro
    USB 연결 테스트 (Apple ID 서명 필요, 무료 계정도 가능하나 7일마다 재설치 필요).

## 프로젝트 구조

- `AppShell.xaml`: 라우트 등록 전용 (5개 메뉴). 좌측 사이드바 대신 상단 폴더탭 방식 UI를 각 페이지 콘텐츠
  위에 `Controls/TopNavBar.xaml`로 직접 얹는 구조 — Shell.TitleView는 MacCatalyst에서 높이 문제로 사용 안 함.
  이 상단 탭바는 폰 화면(좁은 세로 화면)에서는 다른 네비게이션 패턴(예: 하단 탭바)이 필요할 수 있음.
  - 홈 → `Views/HomePage.xaml` (route: home)
  - 협업 허브 → `Views/CollabHubPage.xaml` (route: collabhub)
  - 승인이력 → `Views/ApprovalHistoryPage.xaml` (route: approvalhistory)
  - 예측대조 → `Views/ForecastComparePage.xaml` (route: forecastcompare)
  - 데이터 조회 → `Views/DataLookupPage.xaml` (route: datalookup)
  - 기타: `SettingsPage.xaml`, `AuthFlowPage.xaml`, `ApiLogPopupPage.xaml`

## csproj (`FashionAiDashboard.Client.csproj`) 현재 설정

- `TargetFrameworks`: 현재 `net10.0-maccatalyst`만 있음 (Windows 빌드머신에서는 조건부로
  `net10.0-windows10.0.19041.0` 추가됨). **iOS는 아직 TargetFrameworks에 없음.**
- `Platforms/iOS/` 폴더는 MAUI 기본 템플릿에서 이미 존재함 (AppDelegate.cs, Info.plist, Program.cs,
  Resources) — 새로 만들 필요 없이 TargetFrameworks에 `net10.0-ios`만 추가하면 됨.
- MacCatalyst는 `RuntimeIdentifier`를 `maccatalyst-arm64`로 고정함 — 이유: Release 유니버설(x64+arm64)
  빌드 시 `Microsoft.Identity.Client.Broker`의 네이티브 라이브러리가 arm64만 지원해서 lipo 병합이
  `have the same architectures (arm64) and can't be in the same fat output file` 에러로 실패함.
  iOS 시뮬레이터도 비슷한 이슈가 있을 수 있으니, RuntimeIdentifier를 `iossimulator-arm64`
  (Apple Silicon Mac 기준)로 명시적으로 고정하는 걸 권장.
- Xcode 버전과 net10.0 SDK가 정확히 맞아야 빌드 우회 옵션 없이 빌드됨 (현재 Xcode 26.6 기준으로 맞춰져 있음).

## 빌드/실행 스크립트

- `scripts/rebuild-and-run.sh`: Mac Catalyst 전용 (dotnet build Release maccatalyst-arm64 → 코드사이닝
  수정 → .app 실행). iOS 시뮬레이터용 스크립트는 아직 없음 — 새로 만들어야 함
  (예: `dotnet build -f net10.0-ios -t:Run` 또는 Xcode 시뮬레이터로 배포하는 방식).
- `scripts/fix-mac-codesign.sh`: 코드사이닝 문제 수정 스크립트.

## 디자인 시스템 (다크 테마)

- 배경: `#0a0a0c`
- 카드 배경: `#17171a`
- 브랜드 강조색(핑크): `#F33283` — 캘린더 "오늘" 뱃지, 일정 하이라이트(`#26F33283`), Power BI 히트맵
  그라데이션의 중간색 등 앱 전체에서 반복 사용되는 정체성 색상. 새 UI 만들 때도 이 색을 브랜드 색으로 유지.
- 기본 텍스트: `#f5f5f5`, 보조/흐린 텍스트: `#9a9a9e`

## Power BI 연동 관련 (참고용, 모바일 레이아웃과 직접 관련은 적음)

- HomePage의 여러 차트(매출추이, 카테고리별 재고, 매장 지도, 활동 히트맵)는 Power BI 리포트를
  WebView에 JS 임베드하는 방식 (`ApplyPowerBiVisuals()` in `HomePage.xaml.cs`).
  **중요한 교훈**: 실제 렌더링 크기는 XAML의 `HeightRequest`가 아니라 `Replace(...)` 호출의 인자(픽셀 값)가
  결정함. 두 값을 항상 같이 맞춰야 함.
- Power BI Matrix(테이블/히트맵) 비주얼은 컨테이너 높이에 맞춰 행 높이가 자동으로 늘어나지 않음
  (차트/지도 비주얼과 다름). 셀이 안 채워지고 빈 공간이 생기면 컨테이너를 키우는 게 아니라
  Power BI 포맷 패널에서 폰트 크기를 키워야 함.
- 리포트: group `03dced2c-e5e5-4834-accc-8b700c71934c`, report `2bf0affd-723f-4615-910f-23d79f25b362`

## 모바일 레이아웃 설계 시 고려할 점

1. `DeviceInfo.Idiom` 또는 `OnIdiom<T>`로 Phone/Desktop 레이아웃을 분기해서, 기존 Mac Catalyst
   레이아웃은 그대로 두고 Phone 전용 레이아웃을 추가하는 방식을 우선 검토할 것 (기존 디자인 보존).
2. 현재 HomePage는 가로로 넓은 그리드(캘린더+히트맵+지도가 한 줄, KPI 2x2 + 카드 2개가 한 줄)라서
   아이폰 세로 화면(약 393x852pt, 14 Pro 기준)에서는 세로 스크롤 단일 컬럼 구조로 재배치 필요.
3. 상단 폴더탭 내비게이션도 폰에서는 하단 탭바나 다른 패턴 검토 필요.
4. WebView 기반 Power BI 차트들은 폰 화면 너비에 맞춰 축소되므로 가독성 테스트 필수 — 필요하면
   모바일 전용 리포트 페이지나 확대/축소 UI 고려.

## Git

- 마지막 커밋: `dec4d39` (홈 대시보드 매트릭스/지도 높이 확장) — origin/main과 동기화된 상태.
