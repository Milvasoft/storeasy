/** @type {import('tailwindcss').Config} */
export default {
  darkMode: 'class',
  content: ['./index.html', './src/**/*.{ts,tsx}'],
  theme: {
    extend: {
      colors: {
        // Every color is a CSS variable holding an RGB triplet (src/index.css, ported from the design kit), so one class
        // works in light and dark and the opacity modifier keeps working (bg-fg/10) through the <alpha-value> slot.
        bg: 'rgb(var(--bg) / <alpha-value>)',
        bg2: 'rgb(var(--bg-2) / <alpha-value>)',
        surface: 'rgb(var(--surface) / <alpha-value>)',
        // A sunken area inside a card: nested groups, summaries, code.
        well: 'rgb(var(--well) / <alpha-value>)',
        border: 'rgb(var(--border) / <alpha-value>)',
        borderStrong: 'rgb(var(--border-strong) / <alpha-value>)',
        // Control boundaries, 3:1 on every surface (WCAG 1.4.11).
        borderControl: 'rgb(var(--border-control) / <alpha-value>)',
        fg: 'rgb(var(--fg) / <alpha-value>)',
        fg2: 'rgb(var(--fg-2) / <alpha-value>)',
        fg3: 'rgb(var(--fg-3) / <alpha-value>)',
        accent: {
          DEFAULT: 'rgb(var(--accent) / <alpha-value>)',
          fg: 'rgb(var(--accent-fg) / <alpha-value>)',
          // Accent as text, and as a fill under accent-fg text (storeasy: the same Ultramarine, AA on both themes).
          text: 'rgb(var(--accent-text) / <alpha-value>)',
          fill: 'rgb(var(--accent-fill) / <alpha-value>)',
        },
        success: 'rgb(var(--success) / <alpha-value>)',
        warning: 'rgb(var(--warning) / <alpha-value>)',
        // Warning as text (AA 4.5:1); the fill above is for dots, bars and tints.
        warningText: 'rgb(var(--warning-text) / <alpha-value>)',
        danger: 'rgb(var(--danger) / <alpha-value>)',
        info: 'rgb(var(--info) / <alpha-value>)',
        overlay: 'rgb(var(--overlay) / <alpha-value>)',
      },
      fontFamily: {
        // The system face for everything; the display face is only for the word mark and the public store page.
        display: ['var(--font-display)'],
        sans: ['var(--font-body)'],
        mono: ['var(--font-mono)'],
      },
      boxShadow: {
        // The soft ring of a card, and the shadow of what floats above the page.
        ring: 'var(--sh-ring)',
        float: 'var(--sh-float)',
      },
      borderRadius: {
        xs: 'var(--r-xs)',
        sm: 'var(--r-sm)',
        ctl: 'var(--r-md)', // buttons and fields
        md: 'var(--r-md)',
        lg: 'var(--r-lg)', // cards
        xl: 'var(--r-xl)', // modals
        pill: 'var(--r-pill)',
      },
      transitionDuration: {
        1: 'var(--dur-1)',
        2: 'var(--dur-2)',
        3: 'var(--dur-3)',
      },
      transitionTimingFunction: {
        'out-soft': 'var(--ease)',
      },
      keyframes: {
        'fade-in': { from: { opacity: '0' }, to: { opacity: '1' } },
        'scale-in': { from: { opacity: '0', transform: 'scale(.96)' }, to: { opacity: '1', transform: 'scale(1)' } },
        'slide-up': { from: { opacity: '0', transform: 'translateY(100%)' }, to: { opacity: '1', transform: 'translateY(0)' } },
        'slide-in-right': { from: { opacity: '0', transform: 'translateX(100%)' }, to: { opacity: '1', transform: 'translateX(0)' } },
        'slide-in-left': { from: { opacity: '0', transform: 'translateX(-100%)' }, to: { opacity: '1', transform: 'translateX(0)' } },
        'toast-in': { from: { opacity: '0', transform: 'translateY(12px)' }, to: { opacity: '1', transform: 'translateY(0)' } },
      },
      animation: {
        'fade-in': 'fade-in var(--dur-2) var(--ease) both',
        'scale-in': 'scale-in var(--dur-2) var(--ease) both',
        'slide-up': 'slide-up var(--dur-3) var(--ease) both',
        'slide-in-right': 'slide-in-right var(--dur-3) var(--ease) both',
        'slide-in-left': 'slide-in-left var(--dur-3) var(--ease) both',
        'toast-in': 'toast-in var(--dur-2) var(--ease) both',
      },
    },
  },
  plugins: [],
}
