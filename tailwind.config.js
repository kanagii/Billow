/**
 * Billow design tokens: near-black minimal, dark by default. This file is the single source of truth for colour names.
 * Themed tokens read CSS variables defined in wwwroot/css/theme.css (dark = default, [data-theme='light'] = light).
 * Use token names in markup (bg-surface, text-body, border-line, bg-success/10 ...), never raw Tailwind palette colours.
 * See docs/design-system.md.
 */
const themed = (name) => `rgb(var(--${name}) / <alpha-value>)`;

/** @type {import('tailwindcss').Config} */
module.exports = {
  content: ["./**/*.razor", "./**/*.cs", "./wwwroot/index.html"],
  theme: {
    extend: {
      fontFamily: {
        display: ['"Bricolage Grotesque"', 'ui-sans-serif', 'system-ui', 'sans-serif'],
        sans: ['"IBM Plex Sans"', 'ui-sans-serif', 'system-ui', 'sans-serif'],
      },
      // Type scale (size / line height). Body copy uses Tailwind's text-sm (14px) and the added text-md (15px).
      fontSize: {
        '2xs':   ['11px', { lineHeight: '16px' }],                                  // captions, chart labels
        md:      ['15px', { lineHeight: '22px' }],                                  // form fields, auth copy
        h3:      ['16px', { lineHeight: '22px', fontWeight: '600' }],               // card titles
        h2:      ['20px', { lineHeight: '28px', fontWeight: '600', letterSpacing: '-0.01em' }],  // section titles
        h1:      ['28px', { lineHeight: '34px', fontWeight: '600', letterSpacing: '-0.02em' }],  // page titles
        display: ['40px', { lineHeight: '44px', fontWeight: '600', letterSpacing: '-0.025em' }], // hero numbers, brand headline
      },
      // Corner radii: one per role, so controls, cards and panels never drift.
      borderRadius: {
        control: '10px',  // buttons, inputs, selects, notices
        card:    '16px',  // cards, list groups
        panel:   '20px',  // modals, large panels, brand panel
      },
      // Elevation: dark UIs show depth through surface colour first; shadows only separate floating layers.
      boxShadow: {
        e1: '0 1px 2px rgb(0 0 0 / 0.30)',                                           // controls
        e2: '0 8px 24px -8px rgb(0 0 0 / 0.50)',                                     // popovers, toasts
        e3: '0 24px 64px -16px rgb(0 0 0 / 0.60)',                                   // modals, hero previews
        'inset-top': 'inset 0 1px 0 rgb(255 255 255 / 0.16)',                        // top highlight on filled buttons
      },
      transitionTimingFunction: { smooth: 'cubic-bezier(.2,.7,.2,1)' },  // ease-smooth: entrances, hovers
      colors: {
        // Themed. Values live in wwwroot/css/theme.css (plain CSS, no rebuild needed to change colours)
        canvas:   themed('canvas'),   // app background
        surface:  themed('surface'),  // cards, panels, inputs, navigation
        body:     themed('body'),     // primary text
        muted:    themed('muted'),    // secondary text
        line:     themed('line'),     // borders, dividers
        'line-strong': themed('line-strong'), // input borders, hovered outlines
        tint:     themed('tint'),     // hover, selected, soft highlights
        action:   themed('action'),   // accent: primary buttons, selected filters
        'action-hover': themed('action-hover'), // primary button hover
        onaction: themed('onaction'), // text on action
        brand:    themed('brand'),    // accent text: links, active navigation
        primary:  themed('primary'),  // elevated dark: key financial summaries
        // Fixed semantic colours
        success: '#16A085',
        warning: '#E8A317',
        danger:  '#E63959',
        info:    '#4385D9',
      },
    },
  },
  plugins: [],
};
