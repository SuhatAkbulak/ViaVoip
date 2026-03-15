# ViaVoip

Asterisk tabanlı sesli trafik üzerinde **STT**, **Weaviate (Geo)** ve **Numara Maskeleme** yapan VoIP Gateway.

**Backend** ve **Frontend** iki ayrı uygulama olarak tasarlanmıştır; ayrı çalıştırılır, ayrı deploy edilebilir.

---

## Nasıl başlatılır

**3 terminal** aç (hepsi proje klasöründen):

| Sıra | Ne | Komut | Adres |
|------|-----|--------|--------|
| 1 | Weaviate (lokasyon verisi) | `docker run -p 8081:8080 -p 50051:50051 cr.weaviate.io/semitechnologies/weaviate:1.36.2` | http://localhost:8081 |
| 2 | Backend (API) | `cd ViaVoip.NET && dotnet watch run --project src/ViaGuard.API/ViaGuard.API.csproj` | http://localhost:8812 |
| 3 | Frontend (UI) | `cd ViaVoip.Frontend && npm install && npm run dev` | http://localhost:8813 |

Tarayıcıda **http://localhost:8813** aç → Giriş: **admin** / **admin**.

---

## Backend (ayrı)

.NET API — REST, JWT auth, Weaviate/BiGaraj entegrasyonu.

| Proje | Açıklama |
|-------|----------|
| **ViaGuard.API** | REST API giriş noktası |
| **ViaGuard.Core** | Modeller, interface'ler |
| **ViaGuard.Infrastructure** | CallSessionManager, WeaviateClient, BiGarajClient |
| **ViaGuard.Services** | AssistanceOrchestrator, MaskingService |
| **ViaGuard.Tests** | Unit/integration testleri (şu an solution dışında; `tests/ViaGuard.Tests.csproj`) |

**Çalıştırma:**
```bash
cd ViaVoip.NET
dotnet run --project src/ViaGuard.API/ViaGuard.API.csproj
```

**Hot reload (kod değişince otomatik yeniden başlatma):**
```bash
cd ViaVoip.NET
dotnet watch run --project src/ViaGuard.API/ViaGuard.API.csproj
```
- Adres: http://localhost:8812
- Endpoint’ler: `/health`, `/api/auth/login`, `/api/projectsettings`
- Konfig: `ViaGuard.API/appsettings.json` → `ViaGuard`, `Frontend` (JWT için)

---

## Frontend (ayrı)

React SPA — giriş, Weaviate lokasyon yönetimi; ileride ek sayfa/özellik.

- **Stack:** React, TypeScript, Vite, React Router, Tailwind
- **Auth:** JWT (Backend’e login isteği)

**Çalıştırma:**
```bash
cd ViaVoip.Frontend
npm install
npm run dev
```
- Adres: http://localhost:8813
- Vite proxy: `/api` istekleri Backend’e (http://localhost:8812) yönlendirilir.

**Giriş:** `appsettings.json` → `Frontend:Users` (varsayılan: admin / admin)

---

## Birlikte çalıştırma

1. **Backend:** `dotnet run --project src/ViaGuard.API`
2. **Frontend:** `cd ViaVoip.Frontend && npm run dev`
3. Tarayıcıda Frontend adresi (8813); API çağrıları proxy ile Backend’e (8812) gider.

Weaviate (lokasyon verisi) için:  
`docker run -p 8081:8080 -p 50051:50051 cr.weaviate.io/semitechnologies/weaviate:1.36.2`

---

## Sonraki adımlar

- FastAgiServer, AudioSocketServer, IVoskService
- Weaviate/BiGaraj gerçek API çağrıları
- Persistence: SQL, MongoDB

Mimari: kök dizindeki `ARCHITECTURE.md`.
