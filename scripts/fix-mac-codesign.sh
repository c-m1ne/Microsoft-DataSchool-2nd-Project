#!/bin/bash
# fix-mac-codesign.sh
#
# Mac Catalyst(MAUI) Release 빌드 후 "zsh: killed" 로 앱이 안 열리는 문제 해결 스크립트.
#
# 원인: dotnet build 가 만든 .app 번들 안의 Contents/MonoBundle/*.dylib (예: msalruntime_arm64.dylib) 파일들이
#       패키징 과정에서 서명이 깨진 채로 남아있는데, `codesign --deep` 은 이 폴더(Contents/MonoBundle)까지는
#       자동으로 훑고 들어가지 않아서 재서명이 누락됨 -> macOS 커널이 "tainted" 로 보고 프로세스를 강제 종료(SIGKILL)함.
#
# 해결: 번들 안의 모든 .dylib/.so 를 먼저 개별적으로 재서명한 다음, 번들 전체를 다시 서명(reseal)한다.
#
# 사용법:
#   ./scripts/fix-mac-codesign.sh                 # Release/maccatalyst-arm64 기본 경로 자동 탐색
#   ./scripts/fix-mac-codesign.sh /path/to/App.app  # 특정 .app 경로를 직접 지정
#
# Release 빌드(dotnet build -c Release)를 새로 할 때마다 실행한 뒤 앱을 열어야 함.

set -e

APP="$1"

if [ -z "$APP" ]; then
  REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
  APP=$(find "$REPO_ROOT/front" -type d -name "*.app" -path "*maccatalyst-arm64*" 2>/dev/null | grep -i Release | head -n 1)
fi

if [ -z "$APP" ] || [ ! -d "$APP" ]; then
  echo "오류: .app 번들을 찾을 수 없습니다. 먼저 Release 빌드를 하거나, 경로를 직접 인자로 넘겨주세요."
  echo "예: ./scripts/fix-mac-codesign.sh ~/Desktop/.../FashionAiDashboard.Client.app"
  exit 1
fi

echo "대상 앱 번들: $APP"

echo "1/2) 번들 내부 dylib/so 개별 재서명 중..."
find "$APP" -type f \( -name "*.dylib" -o -name "*.so" \) -exec codesign --force --sign - --timestamp=none {} \;

echo "2/2) 앱 번들 전체 재서명(reseal) 중..."
codesign --force --deep --sign - --timestamp=none "$APP"

echo "완료. 이제 다음 명령으로 앱을 직접 실행해서 확인하세요:"
echo "  \"$APP/Contents/MacOS/$(basename "$APP" .app)\""
