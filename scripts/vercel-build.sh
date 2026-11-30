#!/usr/bin/env bash
# Build script for hosts without .NET preinstalled (Vercel, Netlify): installs the SDK, writes keys, publishes.
set -euo pipefail
cd "$(dirname "$0")/.."
export DOTNET_ROOT="$HOME/.dotnet" PATH="$HOME/.dotnet:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1
if ! command -v dotnet >/dev/null; then
  curl -sSL https://dot.net/v1/dotnet-install.sh -o dotnet-install.sh
  bash dotnet-install.sh --channel 8.0 --install-dir "$HOME/.dotnet"
fi
bash scripts/write-appsettings.sh
dotnet publish Billow.csproj -c Release -o publish
# Netlify/Vercel need the SPA fallback file next to index.html
cp wwwroot/_redirects publish/wwwroot/_redirects 2>/dev/null || true
