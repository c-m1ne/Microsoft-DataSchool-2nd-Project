#!/bin/bash
# rebuild-and-run.sh
#
# 프론트(MAUI Mac Catalyst 앱) 코드를 고친 뒤 "빌드 -> 코드사이닝 수정 -> 재실행"을
# 매번 손으로 하기 번거로워서 한 번에 처리하도록 만든 스크립트.
#
# 백엔드(backend/) 코드만 고쳤을 때는 이 스크립트가 필요 없다 — git push만 하면
# GitHub Actions가 App Service에 자동 배포한다.
#
# 사용법:
#   ./scripts/rebuild-and-run.sh

set -e

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
APP_NAME="FashionAiDashboard.Client"
CLIENT_DIR="$REPO_ROOT/front/FashionAiDashboard.Client"

echo "0/4) 실행 중인 앱 종료..."
osascript -e "tell application \"$APP_NAME\" to quit" 2>/dev/null || true
sleep 1

echo "1/4) dotnet build (Release, maccatalyst, arm64 단일 아키텍처)..."
# -r maccatalyst-arm64: x64+arm64 유니버설(lipo) 빌드를 시도하다가 Microsoft.Identity.Client.Broker의
# msalruntime 네이티브 라이브러리가 x64용을 안 줘서 lipo 병합이 실패하는 문제(2026-09-27)가 있어서
# arm64 하나만 빌드하도록 명시한다. csproj에도 같은 내용을 RuntimeIdentifier로 고정해뒀다.
cd "$CLIENT_DIR"
dotnet build -c Release -f net10.0-maccatalyst -r maccatalyst-arm64

echo "2/4) 코드사이닝 수정..."
cd "$REPO_ROOT"
./scripts/fix-mac-codesign.sh

echo "3/4) 빌드된 .app 경로 찾는 중..."
# RuntimeIdentifier를 arm64로 고정해서 결과물 경로가 항상 고정이라 이 경로를 먼저 본다.
# obj/ 밑에도 이름이 같은 코드사이닝 작업용 임시 .app이 생기므로(2026-09-27, "bundle format
# unrecognized" 에러의 원인이었음) find로 대체 탐색할 땐 obj/는 반드시 제외한다.
APP="$CLIENT_DIR/bin/Release/net10.0-maccatalyst/maccatalyst-arm64/FashionAiDashboard.Client.app"
if [ ! -d "$APP" ]; then
  APP=$(find "$REPO_ROOT/front" -type d -name "*.app" -path "*maccatalyst-arm64*" ! -path "*/obj/*" 2>/dev/null | grep -i Release | head -n 1)
fi
if [ -z "$APP" ] || [ ! -d "$APP" ]; then
  echo "오류: 빌드된 .app을 찾지 못했습니다. 위 빌드 로그를 확인하세요."
  exit 1
fi

echo "4/4) 앱 실행..."
open "$APP"

echo "완료: $APP"
