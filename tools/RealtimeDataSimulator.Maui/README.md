# 실시간 데이터 시뮬레이터 - Mac Catalyst판 (RealtimeDataSimulator.Maui)

`tools/RealtimeDataSimulator`(WPF판)와 같은 역할을 하는 도구를, Mac에서 직접 빌드/실행
할 수 있도록 MAUI(net10.0-maccatalyst)로 다시 만든 버전. 로직(Services 폴더)은 WPF판과
동일 — 카테고리/반품사유 가중치, 이벤트 종류(신규 주문 65% / 반품 15% / 재고조정 10% /
발주-입고 10%), 스키마 관련 주의사항 전부 WPF판 README를 그대로 참고하면 된다.

WPF판과 다른 점은 UI뿐이다: MAUI엔 기본 DataGrid가 없어서, 각 테이블 탭 내용을
고정폭 텍스트로 정렬한 한 줄짜리 행들을 CollectionView에 넣는 방식으로 표를 흉내냈다
(Menlo 모노스페이스 폰트라 컬럼이 줄맞춰 보인다). 화면 자체는 WPF판만큼 화려하진 않지만,
Mac에서 바로 확인 가능하다는 게 핵심.

## 실행 방법 (Mac 터미널에서)

```bash
# 1) backend 폴더에서 실제 연결 문자열 확인
cd backend/FashionAiDashboard.Api
dotnet user-secrets list

# 2) 이 프로젝트를 실행하기 전에 환경변수로 연결 문자열 설정
export FASHIONAI_DB_CONNECTION="Server=tcp:...;Initial Catalog=nqnqdb;...그대로 붙여넣기..."

# 3) 실행
cd ../../tools/RealtimeDataSimulator.Maui
dotnet build -f net10.0-maccatalyst
dotnet run -f net10.0-maccatalyst
```

앱이 뜨면: "실시간 데이터 초기화" 클릭 → 상단 탭에서 보고 싶은 테이블 선택 → "+ 1건
트랜잭션 발생"으로 하나씩 확인하거나 "▶ 실시간 스트리밍"으로 3초마다 자동 생성.

## 참고

- `FASHIONAI_DB_CONNECTION` 환경변수는 그 터미널 세션에서만 유효하다. 매번 export 하기
  귀찮으면 `~/.zshrc`에 추가해도 되지만, 그러면 셸 설정 파일에 DB 비밀번호가 평문으로
  남는다는 뜻이니 개인 Mac에서만 그렇게 하는 걸 권장.
- WPF판과 로직 코드가 지금은 그대로 복사되어 있다(중복). 나중에 둘 다 안정화되면
  공통 클래스 라이브러리로 뽑아서 중복을 없애는 걸 권장하지만, 지금은 각자 독립적으로
  빌드되게 하는 게 더 중요해서 이렇게 뒀다.
