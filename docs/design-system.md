# Billow design system: neutral near-black + teal accent (dark by default)

Colour **values** live in `wwwroot/css/theme.css` (plain CSS, no Tailwind rebuild needed to change them). `tailwind.config.js` only maps token names to those variables.
Use token names in markup. Never use raw Tailwind palette colours or hex. Run `scripts/audit-colors.sh`; it must print nothing.

## Tokens
| Token | Dark (default) | Use |
|---|---|---|
| `canvas` | #0B0B0C | App background |
| `surface` | #141416 | Cards, panels, inputs, navigation |
| `line` | #26262A | Hairline borders |
| `tint` | #1E1E22 | Hover, selected, soft highlights |
| `primary` | #18181B | Elevated dark: key financial summaries |
| `body` | #F4F5FA | Primary text |
| `muted` | #77809A | Secondary text (4.7:1 on surface) |
| `action` / `onaction` | #16A085 / #0B0B0C | Accent: primary buttons, selected filters (6:1) |
| `brand` | #16A085 | Accent text: links, active navigation |
| `success` `warning` `danger` `info` | #16A085 #E8A317 #E63959 #4385D9 | Semantic states |

A light theme exists (`<html data-theme="light">`, no toggle yet). To change the accent, edit `--action` and `--brand` in `theme.css` (alternatives are listed there).

## Rules
1. Neutral blacks for structure, one accent for interaction, semantic colours for meaning. No navy or indigo anywhere.
2. Semantic colours appear as pale tints (`bg-success/15`), dots, icons and left borders. Label text stays `text-body`.
3. Prefer shared classes: `btn-primary`, `btn-ghost`, `btn-danger`, `card`, `chip-success|warning|danger|info|accent|neutral`, `alert-*`.
4. Meaning of badges: payment method (GCash info, Maya success, card/other neutral); usage (Rarely Used warning, Unused danger); trial = warning (danger when urgent).
5. No new colours without a functional reason and an update to this file.

## Developing
Tailwind output is `wwwroot/css/app.css`, rebuilt on `dotnet build`. Hot reload does not rebuild it, so after adding new classes rebuild or keep `npm run watch:css` running, then hard-refresh (Ctrl+F5). Colour value changes in `theme.css` need only a refresh.
