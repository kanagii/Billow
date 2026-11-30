/**
 * Billow design tokens: near-black minimal, dark by default. This file is the single source of truth for colour names.
 * Themed tokens read CSS variables defined in Styles/app.css (dark = default, [data-theme='light'] = light).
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
      colors: {
        // Themed. Values live in wwwroot/css/theme.css (plain CSS, no rebuild needed to change colours)
        canvas:   themed('canvas'),   // app background
        surface:  themed('surface'),  // cards, panels, inputs, navigation
        body:     themed('body'),     // primary text
        muted:    themed('muted'),    // secondary text
        line:     themed('line'),     // borders, dividers
        tint:     themed('tint'),     // hover, selected, soft highlights
        action:   themed('action'),   // accent: primary buttons, selected filters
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
