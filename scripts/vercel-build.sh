#!/usr/bin/env bash
# Vercel build: Vercel has Node (Tailwind) but no .NET, so this installs the .NET 8 SDK, then publishes to publish/wwwroot.
set -euo pipefail
cd "$(dirname "$0")/.."
export DOTNET_ROOT="$HOME/.dotnet" PATH="$HOME/.dotnet:$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
# Vercel's build image may not ship the ICU library the .NET SDK expects; the build tools don't need culture data, so skip it.
export DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1
if ! command -v dotnet >/dev/null; then
  curl -sSL https://dot.net/v1/dotnet-install.sh -o dotnet-install.sh
  bash dotnet-install.sh --channel 8.0 --install-dir "$HOME/.dotnet"
fi
dotnet --version
# Optional: SUPABASE_URL / SUPABASE_ANON_KEY env vars override the committed wwwroot/appsettings.json.
if [[ -n "${SUPABASE_URL:-}" || -n "${SUPABASE_ANON_KEY:-}" ]]; then bash scripts/write-appsettings.sh; fi
dotnet publish Billow.csproj -c Release -o publish
