# ViaVoip UI Kit — Vercel tarzı

Minimal, keskin, yüksek kontrast; siyah-beyaz-gri ağırlıklı, aksan rengiyle vurgu.

---

## 1. Prensipler (Vercel tarzı)

- **Minimal:** Gereksiz süs yok, net hiyerarşi.
- **Kontrast:** Okunabilir metin, belirgin butonlar.
- **Tutarlı boşluk:** 4px tabanlı grid (4, 8, 12, 16, 24, 32).
- **Keskin köşeler:** Küçük radius (0, 4px, 6px, 8px); pill/oval az.
- **Border:** 1px ince çizgiler; hover/focus’ta hafif vurgu.

---

## 2. Renk paleti

| Token | Dark (varsayılan) | Kullanım |
|-------|-------------------|----------|
| `bg` | `#0a0a0a` | Sayfa arka planı |
| `surface` | `#171717` | Kart, sidebar |
| `border` | `#262626` | Çizgiler |
| `muted` | `#737373` | İkincil metin |
| `foreground` | `#fafafa` | Ana metin |
| `accent` | `#3b82f6` (veya marka) | Link, primary buton, vurgu |

Hata / uyarı / başarı: kırmızı / amber / yeşil tonları (minimal kullanım).

---

## 3. Tipografi

- **Font:** Inter (veya Geist); sistem yedeği: `system-ui, sans-serif`.
- **Ölçek:**
  - `text-xs` → 12px, muted
  - `text-sm` → 14px, body
  - `text-base` → 16px, vurgulu body
  - `text-lg` → 18px, alt başlık
  - `text-xl` / `text-2xl` → başlık

Başlıklar: `font-semibold` veya `font-medium`; body: `font-normal`.

---

## 4. Spacing & radius

- **Spacing:** 4, 8, 12, 16, 24, 32 (Tailwind: 1, 2, 3, 4, 6, 8).
- **Radius:** `rounded-none` (0), `rounded` (6px), `rounded-lg` (8px). Form elemanları: `rounded` veya `rounded-lg`.

---

## 5. Bileşen listesi

| Bileşen | Açıklama | Vercel tarzı |
|---------|----------|--------------|
| **Button** | Primary, secondary, ghost, danger | Sade dolgu; hover’da hafif koyulaşma; focus ring |
| **Input** | Text, password | İnce border; focus’ta border + ring |
| **Card** | İçerik konteyneri | Surface bg, 1px border, padding |
| **Badge** | Etiket / durum | Küçük, rounded, muted veya accent |
| **Sidebar** | Sol menü | Koyu surface, ince border-right |
| **NavLink** | Menü linki | Hover bg, active’te sol border veya bg |
| **Alert** | Hata / uyarı / bilgi | Sol border + muted bg |

---

## 6. Klasör yapısı

```
src/
├── components/
│   ├── ui/           # UI kit (primitives)
│   │   ├── Button.tsx
│   │   ├── Input.tsx
│   │   ├── Card.tsx
│   │   ├── Badge.tsx
│   │   └── Alert.tsx
│   ├── Layout.tsx
│   └── ...
├── styles/
│   └── tokens.css    # CSS değişkenleri (isteğe bağlı)
└── ...
```

Tailwind’de token’lar `tailwind.config.js` içinde extend ile tanımlanır; gerekirse `tokens.css` ile CSS değişkenleri de kullanılabilir.

---

## 7. Kullanım

Sayfalarda doğrudan Tailwind sınıfları veya `<Button>`, `<Input>`, `<Card>` gibi bileşenler kullanılır. Tema tek yerde (Tailwind + isteğe bağlı tokens) yönetilir; ileride light mode eklenebilir.
