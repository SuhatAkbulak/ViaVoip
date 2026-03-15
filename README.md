# ViaVoip · ViaGuard

**Asterisk/FreePBX ile çağrı yönetimi** — Gelen aramaları AI agent ile yönetme, PBX'ten çağrı başlatma, planlı alıcıya yönlendirme.


[![.NET](https://img.shields.io/badge/.NET-10-blue)](https://dotnet.microsoft.com/)  
[![React](https://img.shields.io/badge/React-18-blue)](https://reactjs.org/)  
[![Weaviate](https://img.shields.io/badge/Weaviate-1.36.2-lightgrey)](https://weaviate.io/)  
[![FreePBX](https://img.shields.io/badge/FreePBX-Asterisk-orange)](https://www.freepbx.org/)


---

## Nedir?

ViaVoip, Asterisk/FreePBX üzerinde **çağrı akışını ve AI agent entegrasyonunu** yöneten bir araç setidir. Amaçlar:

- **PBX üzerinden çağrı başlatma** — Uygulama içinden (panel/API) PBX üzerinden giden arama başlatmak.
- **Planlanan alıcıya ulaştırma** — Gelen çağrıların, tanımlı plana göre doğru (planlanan) alıcıya iletilmesini sağlamak.
- **Vektörel arama yapmak ve planlama** — Weaviate DB ile bir'den fazla vektörel veri tabanı yönetmek,vektörel arama sırasında kullanıcıcak verileri JSONABLE ile Weaviate aktarma ve ai agentların kolaylıkla arama yapabilmesi için rest api serversi.
- **REST API ve Swagger** — Projede Swagger ile dokümante edilmiş REST API vardır; ekli santral üzerinden API ile çağrı başlatabilir, planlanan çağrı tanımlayabilir ve benzeri işlemleri dış projelerden yapabilirsiniz. 

> **Not:** ViaVoip; numara maskeleme, planlı çağrı ve AVA için vektör DB (Weaviate) arama sunumu sağlar. STT/TTS odaklı bir proje değildir. Gelecekte birden çok FreePBX için STT/TTS ve ChatBot çözümleri eklenebilir.

> **Not (ayrı):** Dışarıdan gelen aramaları, [AVA](https://github.com/hkjarral/AVA-AI-Voice-Agent-for-Asterisk) gibi bir AI agent ile FreePBX.yaml dağıtımına ekleyerek yönetebilirsiniz.


## Türkiye'deki firmalar (VoIP / SIP trunk) Hakkında Genel Bilgi

Asterisk/FreePBX ile kullanılabilecek, Türkiye’de hizmet veren bazı VoIP / SIP trunk ve iletişim sağlayıcıları:

| Firma | Not |
|-------|-----|
| [**NETGSM**](https://www.netgsm.com.tr) | SMS, sanal santral, SIP trunk ve API ile sesli arama hizmetleri. |
| [**Turkcell**](https://www.turkcell.com.tr/kurumsal) | Kurumsal ses ve SIP çözümleri. |
| [**Türk Telekom**](https://www.turktelekom.com.tr/kurumsal) | Kurumsal sabit ve VoIP hatları. |
| [**Türk Telekom**](https://www.turktelekom.com.tr/kurumsal) | Kurumsal sabit ve VoIP hatları. |

Bu listeye başka sağlayıcılar da eklenebilir; ViaVoip, bu tür trunk’lara bağlı Asterisk/FreePBX üzerinde çalışacak şekilde tasarlanmıştır.

> **Not (SIP Trunk ücretlendirme):** SIP Trunk ile dış hat aramalarında sık gözlemlenen bir durum: Firmaların politikasına göre her çağrı, ilk açıldığında **minimum 60 saniye** veya **20 saniye** üzerinden ücretlendirilebiliyor. Örneğin 5 saniyelik bir konuşma olsa bile kurum sizi 20 veya 60 saniye olarak faturalandırmış olabilir. Trunk seçerken minimum ücretlendirme süresini mutlaka kontrol edin. 

---
 
### Neyi Amaçladık ?

- **Tek temas noktası:** Asterisk/FreePBX ile iletişimi **AGI/ARI** üzerinden topluyoruz; tüm çağrı kontrolü ve yönlendirme ViaGuard üzerinden.
- **İki düzlem:** **Kontrol düzlemi** (AGI) çağrı akışı, yönlendirme ve planlı alıcıya ulaştırmayı yönetir; **veri/entegrasyon düzlemi** (API, Weaviate, harici API'ler) panel, planlı çağrı ve AI agent ile konum/veri aramasını sağlar.
- **Panel ve API:** Giden aramayı PBX'ten başlatma, gelen aramayı AI agent veya planlanan alıcıya yönlendirme, numara maskeleme ve Weaviate veritabanı yönetimi tek frontend ve REST API ile.

## Örnek kullanım senaryoları

### Senaryo 1: Numara maskeleme (müşteri – hizmet veren)

Geliştirdiğiniz projede **müşteri telefon numarası** ve **hizmet veren telefon numarası** var; iki tarafın da birbirinin numarasını görmesini istemiyorsunuz. Bu senaryo da **REST API** ile planlanır; farkı, tetikleme anında **çağrının doğrudan başlamasıdır** (bekleyen bir “X numarasına gelince” kuralı yok, iki bacak hemen açılır).

**Akış:** API isteği ile tetiklenir; FreePBX üzerinde seçtiğiniz trunk ile **iki ayrı arama** anında başlatılır:

1. Müşteri numarası çalar → Müşteri cevap verir  
2. Hizmet verenin numarası çalar → Hizmet veren cevap verir  
3. İki bacak birleştirilir → **Çağrı başlar** (iki taraf da sadece santral numarasını görür)

**Ek seçenekler:** Bu senaryoya KVKK aydınlatma metni dinletme eklenebilir; ses kayıtları S3 bucket’a taşınabilir. Bu senaryo, birden çok sanal santral hizmeti veren firmalarda zaten yaygın kullanılıyor.

> **Not:** Bu senaryoda iki dış arama açıldığı için ses paketinizden **2x** (çift) kredi düşer.

---

### Senaryo 2: Gelecek çağrı planlama

Müşteri “biraz sonra şu numarayı arayacak”; siz de **X numarasına** gelen çağrıda **planlanan (hedef) numarayı** otomatik arayıp bağlamak istiyorsunuz.

**API ile planlama:** REST API (Swagger) üzerinden şu bilgi verilir:

- **Gösterilecek / aranacak numara (X):** Müşteriye gösterdiğiniz numara (örn. 0850 xxx xx xx). Müşteri bu numarayı arayacak.
- **Planlanan numara:** X numarasına çağrı geldiğinde **aranacak ve bağlanacak** hedef numara (hizmet veren, operatör vb.).

**Akış:**

1. API ile planlama kaydı oluşturulur: “X numarasına gelen çağrıda Y numarasını ara ve bağla.”
2. Müşteri **X numarayı** arar.
3. Sistem **Y (planlanan) numarayı** arar; cevap verilince iki taraf birleştirilir → **Çağrı başlar.**

Böylece “gelecekte yapılacak” çağrı, tek bir hedef numara üzerinden planlanıp otomatik yönlendirilmiş olur.

> **Not:** Bu senaryoda ses paketinizden **1x** (tek) kredi düşer.Ayrıca bu opsiyon için FreePBX üzerinden asterikx dial plan eklenmelidir.

---

### Katmanlar ve bileşenler

```mermaid
flowchart TB
    subgraph Telefoni["Telefoni"]
        PSTN[PSTN / Dış arama]
        PBX[Asterisk / FreePBX]
        PSTN <--> PBX
    end

    subgraph ViaGuard["ViaGuard Backend"]
        AGI[AGI Server\nçağrı kontrolü]
        ARI[ARI Client\nolay / kanal]
        API[REST API\npanel, planlı çağrı]
        SVC[Services\nmaskeleme, yönlendirme]
        AGI --> SVC
        ARI --> SVC
        API --> SVC
    end

    subgraph Panel["Panel"]
        UI[Web Arayüz]
        UI --> API
    end

    subgraph Harici["Harici servisler"]
        W[Weaviate\nvektör arama]
        AVA[AI Agent\nörn. AVA]
    end

    PBX <-->|AGI / ARI| AGI
    SVC <--> W
    SVC -.->|opsiyonel| AVA
```

### Bileşenlerin rolleri

| Bileşen | Amaç |
|---------|------|
| **AGI Server** | Asterisk'ten gelen çağrıyı alır; yönlendirme, DIAL, planlı alıcı ve AI agent'a devretme kararını uygular. |
| **ARI Client** | Çağrı olaylarını (channel, bridge, hangup) takip eder; kanal üzerinden ek kontrol (ör. transfer) için kullanılır. |
| **REST API** | Panelden giden arama başlatma, planlı çağrı tanımlama, Weaviate/ayar yönetimi; JWT/API key ile güvenlik. |
| **Services** | Numara maskeleme, planlanan alıcıya ulaştırma, belirli numaradan gelen çağrıyı AI agent'a yönlendirme mantığı. |
| **Weaviate** | Konum/veri için vektör arama; AVA gibi AI agent'lar bu servisi kullanabilir. |

### Çağrı akışı (özet)

```mermaid
flowchart LR
    subgraph Gelen["Gelen"]
        Dış[Dış arama] --> PBX[Asterisk/FreePBX]
        PBX --> ViaGuard[ViaGuard]
        ViaGuard --> AI[AI Agent]
        ViaGuard --> Planlı[Planlanan alıcı]
    end
    subgraph Giden["Giden"]
        Panel[Panel / API] --> ViaGuard2[ViaGuard]
        ViaGuard2 --> PBX2[PBX]
        PBX2 --> Hedef[Hedef numara]
    end
```

### Sistem şeması

```mermaid
flowchart TB
    subgraph External["Dış Sistemler"]
        A[Asterisk / FreePBX]
        W[Weaviate]
        B[BiGaraj / Harici API]
    end

    subgraph ViaGuard["ViaGuard Backend (.NET)"]
        AGI[AGI Server]
        API[ViaGuard API]
        CORE[Core / Services]
        AGI --> CORE
        API --> CORE
        CORE --> W
        CORE --> B
    end

    subgraph Frontend["ViaVoip Frontend (React)"]
        UI[Web Arayüz]
        UI --> API
    end

    A <-->|AGI / ARI / RTP| AGI
```

---

## Kazanımlar

| Kazanım | Açıklama |
|--------|----------|
| **Numara maskeleme** | CallerID maskeleme ile müşteri ve servis sağlayıcı birbirinin gerçek numarasını görmez (KVKK uyumu). |
| **Dial plan kullanımı** | Çağrı sırasında ses kayıtlarını alma (AWS S3), aktarma; KVKK metni dinletme; çağrı yönetimi. |
| **Planlı çağrı aracı** | Zamanlanmış / planlı aramalar tek panelden yönetilir. |
| **AVA için vektör DB** | Weaviate tabanlı özelleşmiş arama servisi; AVA AI Voice Agent ile entegre kullanılabilir. |
| **Tek panel** | Çağrılar, planlı aramalar, yönlendirme kuralları ve Weaviate veritabanları tek frontend'den yönetilir. |
| **Asterisk ile uyum** | AGI/ARI ile mevcut Asterisk kurulumuna entegre çalışır. |
| **Modüler mimari** | Backend (.NET) ve Frontend (React) ayrı; bağımsız geliştirme ve deploy. |

---

## Proje yapısı

```
ViaVoip/
├── ViaVoip.NET/              # Backend (.NET 10)
│   └── src/
│       ├── ViaGuard.API/     # REST API, JWT, Swagger
│       ├── ViaGuard.Core/    # Modeller, interface'ler
│       ├── ViaGuard.Infrastructure/  # AGI, ARI, Weaviate, DB
│       └── ViaGuard.Services/       # İş mantığı
├── ViaVoip.Frontend/         # SPA (React + Vite + Tailwind)
│   └── src/
│       ├── api/              # API client (calls, agi, virtualpbx, client)
│       ├── auth/             # AuthContext, giriş yönetimi
│       ├── components/       # Layout, VirtualPBXSection, ui (Button, Card, Input, Alert, Badge)
│       ├── pages/            # Home, Login, AllCalls, MaskedCall, DirectPlanner, RoutingCalls, ProjectSettings, WeaviateDbs, WeaviateDbDetail
│       ├── App.tsx
│       └── main.tsx
└── scripts/
```

---

## Hızlı başlangıç

> **Genel not:** Bu proje şu an **sadece geliştirme aşamasındadır** ve **kapalı ağda** (güvenli / izole ortamda) çalıştırılmak üzere hazırlanmıştır.

| Sıra | Servis | Komut | Adres |
|------|--------|--------|--------|
| 1 | Backend | `cd ViaVoip.NET && dotnet watch run --project src/ViaGuard.API/ViaGuard.API.csproj` | http://localhost:8812 |
| 2 | Frontend | `cd ViaVoip.Frontend && npm install && npm run dev` | http://localhost:8813 |

Tarayıcı: **http://localhost:8813** → Giriş: **admin** / **admin**.

---

## Yol haritası

- **Mevcut odak:** Numara maskeleme, planlı çağrı, REST API (Swagger), ekli santral ile çağrı başlatma, Weaviate vektör arama (AVA için), Dial Plan (KVKK metni, S3 kayıt hedefi).
- **Planlanan:** AGI/AudioSocket tam entegrasyonu, çağrı kayıtlarının S3’e aktarımı, daha zengin admin paneli.
- **Planlanan:** AGI katmanını **ViaVoip.Agis** gibi ayrı bir modül olarak ele almak değerlendirilebilir.
- **Planlanan:** ViaVoip, [**AVA – AI Voice Agent for Asterisk**](https://github.com/hkjarral/AVA-AI-Voice-Agent-for-Asterisk) için özelleşmiş vektör DB arama servisi sunar; konum/veri aramaları bu API üzerinden yapılabilir.

---

## English

**Asterisk/FreePBX call orchestration** — Manage incoming calls with an AI agent, originate calls via PBX, route to planned recipients.

### What is it?

ViaVoip is a **call flow and AI agent integration** layer on top of Asterisk/FreePBX. Goals:

- **Originate calls via PBX** — Start outbound calls from the app (panel/API) through the PBX.
- **Deliver to planned recipient** — Route incoming calls to the right (planned) recipient.
- **Vector search and planning** — Manage multiple Weaviate databases, expose a REST API so AI agents can perform vector search easily.
- **REST API and Swagger** — Documented REST API; start calls, define planned calls, and integrate from external projects via the connected PBX.

> **Note:** ViaVoip provides number masking, planned calls, and vector DB (Weaviate) search for [AVA](https://github.com/hkjarral/AVA-AI-Voice-Agent-for-Asterisk). It is not an STT/TTS-focused project. STT/TTS and ChatBot solutions for multiple FreePBX may be added in the future.

> **Note (separate):** Incoming external calls can be managed by an AI agent (e.g. AVA) by adding it to your FreePBX.yaml deployment.

### Example usage scenarios

**Scenario 1: Number masking (customer – service provider)**  
You have **customer** and **service provider** phone numbers; neither side should see the other’s number. This scenario is also **planned via REST API**; the difference is that the call **starts immediately** when triggered (no “when X is called” rule — both legs are opened at once). Flow: API request triggers two outbound calls via your trunk; customer rings → answers; provider rings → answers; legs are bridged → **Call starts** (both see only the PBX number). Optional: KVKK/GDPR announcement, S3 recording. **Credit:** **2x** (two outbound legs).

**Scenario 2: Planned / future call**  
The customer will “call number X soon”; you want **when X is called** to automatically call the **planned (target) number** and bridge. **API:** Define X (number shown to customer) and Y (number to call when X receives a call). Flow: (1) Create plan via API; (2) Customer calls X; (3) System calls Y and bridges → **Call starts.** **Credit:** **1x**. This option requires an Asterisk dial plan on FreePBX.

### Benefits

| Benefit | Description |
|--------|-------------|
| **Number masking** | CallerID masking so customer and provider don’t see each other’s real numbers (GDPR/KVKK). |
| **Dial plan usage** | Call recording (e.g. AWS S3), transfer; play KVKK/GDPR text; call control. |
| **Planned-call tool** | Schedule and manage planned calls from one panel. |
| **Vector DB for AVA** | Weaviate-based search service for AVA AI Voice Agent. |
| **Single panel** | Calls, planned calls, routing, Weaviate DBs from one frontend. |
| **Asterisk-native** | Integrates via AGI/ARI. |
| **Modular** | Backend (.NET) and Frontend (React) separate. |

### Quick start

> **General note:** This project is **in development only** and intended to run in a **closed/private network** (secure, isolated environment).

| Step | Service | Command | URL |
|------|--------|--------|-----|
| 1 | Backend | `cd ViaVoip.NET && dotnet watch run --project src/ViaGuard.API/ViaGuard.API.csproj` | http://localhost:8812 |
| 2 | Frontend | `cd ViaVoip.Frontend && npm install && npm run dev` | http://localhost:8813 |

Browser: **http://localhost:8813** → Login: **admin** / **admin**.

### Roadmap

- **Current focus:** Number masking, planned calls, REST API (Swagger), Weaviate vector search (for AVA), Dial Plan (KVKK text, S3 recording goal).
- **Planned:** Full AGI/AudioSocket integration, S3 recording upload, richer admin panel; **ViaVoip.Agis** as a separate AGI module; AVA vector DB search API.

---
