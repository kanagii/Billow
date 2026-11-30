#!/usr/bin/env bash
# Writes wwwroot/appsettings.json from environment variables SUPABASE_URL and SUPABASE_ANON_KEY.
set -euo pipefail
: "${SUPABASE_URL:?Set SUPABASE_URL}"
: "${SUPABASE_ANON_KEY:?Set SUPABASE_ANON_KEY}"
cat > "$(dirname "$0")/../wwwroot/appsettings.json" <<JSON
{
  "SupabaseUrl": "${SUPABASE_URL}",
  "SupabaseAnonKey": "${SUPABASE_ANON_KEY}"
}
JSON
echo "wwwroot/appsettings.json written."
