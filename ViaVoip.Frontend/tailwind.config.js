/** @type {import('tailwindcss').Config} */
export default {
  content: [
    "./index.html",
    "./src/**/*.{js,ts,jsx,tsx}",
  ],
  theme: {
    extend: {
      fontFamily: {
        sans: ['Inter', 'system-ui', '-apple-system', 'sans-serif'],
      },
      colors: {
        // Vercel-style: neutral dark theme
        background: '#0a0a0a',
        surface: '#171717',
        border: '#262626',
        muted: '#737373',
        foreground: '#fafafa',
        accent: '#3b82f6',
        // Tailwind uyumu için alias
        vg: {
          bg: '#0a0a0a',
          surface: '#171717',
          border: '#262626',
          muted: '#737373',
          fg: '#fafafa',
          accent: '#3b82f6',
          'accent-hover': '#2563eb',
          danger: '#ef4444',
          success: '#22c55e',
          warning: '#f59e0b',
        },
      },
      borderRadius: {
        vg: '6px',
        'vg-lg': '8px',
      },
      boxShadow: {
        vg: '0 1px 2px 0 rgb(0 0 0 / 0.05)',
        'vg-md': '0 4px 6px -1px rgb(0 0 0 / 0.1), 0 2px 4px -2px rgb(0 0 0 / 0.1)',
      },
    },
  },
  plugins: [],
}
