#!/usr/bin/env bash
# ═══════════════════════════════════════════════════════════════
# File        : publish-to-github.sh (.sh)
# Description : One-shot: attach this repo to GitHub, push main and tag the current version.
# Author      : DeZ4p | https://t.me/DeZ4p | https://github.com/DeZ4p | babak.inj3ct0r@gmail.com
# Usage       : ./scripts/publish-to-github.sh <github-user> [repo-name]
# ═══════════════════════════════════════════════════════════════
set -euo pipefail

if [[ $# -lt 1 ]]; then
    echo "usage: $0 <github-user> [repo-name]" >&2
    exit 2
fi

USER_SLUG="$1"
REPO="${2:-GtaVPlayApp}"
REMOTE="https://github.com/${USER_SLUG}/${REPO}.git"

cd "$(dirname "$0")/.."

if ! git rev-parse --is-inside-work-tree >/dev/null 2>&1; then
    echo "error: not a git repository" >&2
    exit 1
fi

if git remote get-url origin >/dev/null 2>&1; then
    git remote set-url origin "$REMOTE"
else
    git remote add origin "$REMOTE"
fi

echo "→ pushing main to $REMOTE"
git push -u origin main

VERSION="$(grep -oP '(?<=<Version>)[^<]+' GtaVPlayApp.csproj | head -1)"
if git rev-parse "v${VERSION}" >/dev/null 2>&1; then
    echo "→ tag v${VERSION} already exists locally, skipping"
else
    git tag -a "v${VERSION}" -m "Release v${VERSION}"
    git push origin "v${VERSION}"
fi

echo
echo "✅ done. Next, open https://github.com/${USER_SLUG}/${REPO}/releases/new"
echo "   tag v${VERSION} · attach the installer, portable and source zips."
