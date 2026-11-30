#!/usr/bin/env bash
# Lists Tailwind palette colours and raw hex values used in markup instead of Billow design tokens.
cd "$(dirname "$0")/.."
PAL='(slate|gray|zinc|neutral|stone|red|orange|amber|yellow|lime|green|emerald|teal|cyan|sky|blue|indigo|violet|purple|fuchsia|pink|rose)'
echo "== Raw palette classes (replace with tokens; see docs/design-system.md) =="
grep -rnoE --include=*.razor "\b(bg|text|border|ring|from|to|via|divide|outline|fill|stroke|accent|decoration)-${PAL}-[0-9]{2,3}(/[0-9]+)?" . | sed 's/^\.\///' | sort | uniq -c | sort -rn
echo; echo "== Deprecated aliases (paper, ink-*) =="
grep -rnE --include=*.razor "\b(bg|text|border|ring)-(paper|ink-[0-9]+)" . | sed 's/^\.\///'
echo; echo "== Raw hex in markup =="
grep -rnE --include=*.razor --include=*.cs "#[0-9A-Fa-f]{6}\b" . | sed 's/^\.\///'
