# Billow design system

Dark-first, neutral near-black surfaces, one teal accent, semantic colours only for meaning. Calm and precise, like a
good banking app: hierarchy comes from type, spacing and surface tone, not from gradients or glow.

Where things live:
- **Colour values**: `wwwroot/css/theme.css` (plain CSS variables, change without a Tailwind rebuild).
- **Token names, type scale, radii, shadows**: `tailwind.config.js`.
- **Component classes** (`btn-*`, `input`, `card`, `notice-*` ...): `Styles/app.css`.
- Run `scripts/audit-colors.sh` before committing. It must print nothing.

## Colour

| Token | Dark (default) | Role |
|---|---|---|
| `canvas` | #0B0B0C | App background, inset fields on auth screens |
| `surface` | #141416 | Cards, panels, navigation, default inputs |
| `tint` | #1E1E22 | Hover, selected rows, soft highlights |
| `primary` | #18181B | Elevated dark for key financial summaries (legacy name, not the accent) |
| `line` | #26262A | Hairline borders and dividers |
| `line-strong` | #3A3A40 | Input borders, hovered outlines |
| `body` | #F4F5FA | Primary text (16.9:1 on surface) |
| `muted` | #8B90A0 | Secondary text (5.8:1 on surface, 5.2:1 on tint) |
| `action` / `onaction` | #16A085 / #0B0B0C | **Primary**: the one main button per view, selected filters (6.0:1) |
| `action-hover` | #1AB395 | Primary button hover (7.4:1 with onaction) |
| `brand` | #16A085 | Accent text: links, active navigation |
| `success` `warning` `danger` `info` | #16A085 #E8A317 #E63959 #4385D9 | Semantic states only |

**Primary** = teal (`action`). **Secondary** = neutral (`surface` + `line`, used by `btn-secondary`). **Accent** = teal
text (`brand`) for links and active states. There is no second brand hue on purpose.

Rules:
1. Neutral for structure, teal for interaction, semantic colours for meaning. No raw Tailwind palette colours, no hex, no `white`.
2. Semantic colours appear as pale tints (`bg-success/10`), dots and coloured edges. Label text stays `text-body`.
3. Gradients only as a faint radial wash on large brand areas (the auth brand panel). Never on cards or buttons.
4. A light theme exists (`<html data-theme="light">`, no toggle yet).

## Typography

Display: **Bricolage Grotesque** (`font-display`, all h1-h3). Text: **IBM Plex Sans** (`font-sans`). Numbers that line up use `tabular-nums`.

| Class | Size / line | Weight | Use |
|---|---|---|---|
| `text-display` | 40 / 44 | 600 | Hero numbers, brand headline |
| `text-h1` | 28 / 34 | 600 | Page titles |
| `text-h2` | 20 / 28 | 600 | Section titles |
| `text-h3` | 16 / 22 | 600 | Card titles |
| `text-md` | 15 / 22 | 400 | Form fields, auth copy |
| `text-sm` | 14 / 20 | 400-500 | Default body text |
| `text-xs` | 12 / 16 | 500-600 | Labels, meta, hints |
| `text-2xs` | 11 / 16 | 600 | Chips, chart labels |

Use 800 (`font-extrabold`) only for the wordmark and very large numbers.

## Spacing

Tailwind's 4px scale, limited to these steps: **4, 8, 12, 16, 20, 24, 32, 40, 48** (`1 2 3 4 5 6 8 10 12`).
- Inside a control: 12-14px horizontal padding.
- Between a label and its field: 6px (`field-label`). Between fields: 20px (`space-y-5`).
- Inside a card: 16px (`p-4`), 20px for summary cards. Between cards: 12px (`gap-3`). Between sections: 24-32px.

## Radii

| Class | Value | Use |
|---|---|---|
| `rounded-control` | 10px | Buttons, inputs, selects, notices |
| `rounded-card` | 16px | Cards, list groups, alert banners |
| `rounded-panel` | 20px | Modals, large panels, auth brand panel |
| `rounded-full` | pill | Chips, avatars, filter pills |

## Elevation

Depth comes from surface tone first (`canvas` < `surface` < `tint`), then a 1px `ring-line`. Shadows only for things that float.

| Class | Use |
|---|---|
| `shadow-e1` | Controls (inputs, filled buttons) |
| `shadow-e2` | Popovers, toasts |
| `shadow-e3` | Modals, the auth preview card |

## Components

| Class | Notes |
|---|---|
| `btn-primary` | Teal fill, top highlight, hover `action-hover`, press scale .98, disabled 50% |
| `btn-secondary` (`btn-ghost`) | Neutral surface + ring; hover tint |
| `btn-danger` | Pale red tint + red ring (never solid red) |
| `btn-sm` / `btn-lg` | 32px-ish compact, 44px full-width forms |
| `spinner` | Inherits text colour; put inside a busy button |
| `link` | Teal, underline on hover |
| `field-label`, `field-hint` | Label above, hint below a field |
| `input` | 44px, canvas fill, strong border: auth and other primary forms. Plain inputs get the compact default style |
| `input-addon` | Icon button inside an input (see `Components/PasswordField.razor`) |
| `card`, `card-inset`, `panel` | Surface, sunken, floating |
| `chip-*` | neutral, accent, success, warning, danger, info |
| `notice-*` | Inline result messages in forms |
| `alert-*` | Page-level banners with a coloured edge |

## Interactive states

| State | Treatment |
|---|---|
| Hover | Buttons lighten (`action-hover` or `tint`); inputs border to `line-strong` |
| Focus (keyboard) | 2px `action` outline, 2px offset, on every focusable element |
| Focus (input) | `action` border + 4px `action/15` ring |
| Active | `scale(.98)` on buttons |
| Disabled | 50-60% opacity, `not-allowed` cursor, no hover change |
| Loading | Button disabled, `spinner` + verb in progress ("Signing in…"); the whole form uses `<fieldset disabled>` |
| Invalid | `aria-invalid="true"`: red border; message in a `notice-danger` linked by `aria-describedby` |

Motion: 150ms colour/shadow transitions, 360ms `enter` fade-up for content that appears. `prefers-reduced-motion` turns all of it off.

## Accessibility checklist

- Text 4.5:1 minimum (all tokens above pass on `surface`).
- Every input has a `<label for>`; forms are real `<form>` elements so Enter submits.
- Icon-only buttons have `aria-label`; toggles use `aria-pressed`.
- Pinch zoom stays enabled.

## Developing

Tailwind output is `wwwroot/css/app.css`, rebuilt on `dotnet build`. Hot reload does not rebuild it, so after adding new
classes rebuild or keep `npm run watch:css` running, then hard-refresh (Ctrl+F5). Colour value changes in `theme.css`
need only a refresh.
