#!/usr/bin/env bash
set -uo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

if [ -d "$root/playwright" ]; then
  rm -rf "$root/.playwright"
  mv "$root/playwright" "$root/.playwright"
fi

export PLAYWRIGHT_BROWSERS_PATH="/home/playwright-browsers"
export PLAYWRIGHT_NODEJS_PATH="$root/.playwright/node/linux-x64/node"

echo "Installing Chromium OS dependencies..."
apt-get update -qq && apt-get install -y -qq --no-install-recommends \
  libnss3 libnspr4 \
  libatk1.0-0t64 libatk-bridge2.0-0t64 libatspi2.0-0t64 \
  libxcomposite1 libxdamage1 libxfixes3 libxrandr2 \
  libgbm1 libxkbcommon0 libasound2t64 \
  || echo "WARNING: dependency install failed; Chromium will not launch."

echo "Ensuring Playwright chromium-headless-shell in $PLAYWRIGHT_BROWSERS_PATH..."
mkdir -p "$PLAYWRIGHT_BROWSERS_PATH"
"$PLAYWRIGHT_NODEJS_PATH" "$root/.playwright/package/cli.js" install chromium-headless-shell

printf "Playwright node version: %s\n" "$("$PLAYWRIGHT_NODEJS_PATH" -v)"
chrome="$(compgen -G "$PLAYWRIGHT_BROWSERS_PATH/chromium_headless_shell-*/chrome-linux/headless_shell" | head -n1)"
if [ -n "$chrome" ]; then
  printf "Playwright chromium version: %s\n" "$("$chrome" --version)"
fi

dll="$root/Ozds.Server.dll"
cd "$root" || exit 1
exec dotnet "$dll"
