# N-Tier Mimari (API)

Katmanlar ve akış:

```
[API - Presentation]  →  [Services - Business]  →  [Infrastructure - Data]
     Controllers              I*Service                    I*Repository
                                   ↓                            ↓
                            ProjectSettingsService      ProjectSettingsRepository
                                                              ↓
                                                        ViaGuardDbContext (SQL, via_*)
```

## Katmanlar

| Katman | Proje | İçerik |
|--------|--------|--------|
| **Presentation** | ViaGuard.API | Controllers; sadece service interface'lerini kullanır |
| **Business** | ViaGuard.Services | İş kuralları; repository interface'lerini kullanır |
| **Data / Infrastructure** | ViaGuard.Infrastructure | DbContext, Repository implementasyonları, Weaviate/BiGaraj client'ları |
| **Core** | ViaGuard.Core | Entity'ler, DTO'lar, interface'ler (I*Repository, I*Service) |

## DI Kayıtları (Program.cs)

- `AddViaGuardInfrastructure(configuration)` — DbContext, Repository'ler, Weaviate, BiGaraj, CallSessionManager
- `AddViaGuardServices()` — ProjectSettingsService, MaskingService, AssistanceOrchestrator

## Örnek: Yeni entity ekleme

1. **Core:** `Models/MyEntity.cs`, `Interfaces/IMyEntityRepository.cs`, `Interfaces/IMyEntityService.cs`
2. **Infrastructure:** `Data/Repositories/MyEntityRepository.cs`, `ViaGuardDbContext`'e `DbSet<MyEntity>`, `DependencyInjection.cs`'e repository kaydı
3. **Services:** `MyEntityService.cs`, `DependencyInjection.cs`'e service kaydı
4. **API:** `Controllers/MyEntityController.cs` → sadece `IMyEntityService` inject edilir
