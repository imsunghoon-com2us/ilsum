#!/usr/bin/env bash
# WebGL 빌드(Builds/WebGL)를 GitHub Pages(gh-pages 브랜치)에 배포한다.
# 사용법: 에디터 메뉴 Ilsum/Build WebGL 로 빌드한 뒤  ./Tools/deploy-pages.sh
# gh-pages 브랜치는 매번 단일 커밋으로 덮어쓴다(force push). main 브랜치는 건드리지 않는다.
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
SRC="$ROOT/Builds/WebGL"

if [ ! -f "$SRC/index.html" ]; then
  echo "오류: $SRC/index.html 이 없습니다. 먼저 에디터 메뉴 'Ilsum/Build WebGL' 로 빌드하세요." >&2
  exit 1
fi

REMOTE="$(git -C "$ROOT" remote get-url origin)"
REV="$(git -C "$ROOT" rev-parse --short=7 HEAD)"
TMP="$(mktemp -d)"
trap 'rm -rf "$TMP"' EXIT

cp -R "$SRC"/. "$TMP"/
touch "$TMP/.nojekyll"          # Jekyll 처리 방지

cd "$TMP"
git init -q -b gh-pages
git add -A
git -c user.name="$(git -C "$ROOT" config user.name)" -c user.email="$(git -C "$ROOT" config user.email)" \
  commit -q -m "배포: $REV"
git push -q --force "$REMOTE" gh-pages:gh-pages

echo "gh-pages 푸시 완료 (main $REV). Pages 반영까지 1~2분 걸립니다."
