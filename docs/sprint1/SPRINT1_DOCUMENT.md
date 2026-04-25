# Sprint 1 — Foundation

**Sprint Goal:** Establish the full solution structure, clean architecture, database design, and initial API scaffolding.

---

## What Was Built

### Solution Structure
```
C:\Repositories\Videx\
├── Videx.sln
├── src\
│   ├── Videx.Domain\          - Entities, interfaces, enums, common
│   ├── Videx.Application\     - DTOs, service interfaces, mappings
│   ├── Videx.Infrastructure\  - EF Core, repositories, service impls
│   └── Videx.API\             - ASP.NET Core Web API
├── tests\
│   ├── Videx.Domain.Tests\
│   ├── Videx.Application.Tests\
│   └── Videx.API.Tests\
├── frontend\                  - Vue.js 3 SPA
└── docs\
```

### Domain Layer (Videx.Domain)
- **Entities:** `ApplicationUser`, `Business`, `StoreLocation`, `Video`, `Subscription`, `Payment`, `BaseEntity`
- **Enums:** `VideoStatus`, `SubscriptionStatus`, `PaymentStatus`, `UserRole`
- **Interfaces:** `IRepository<T>`, `IUnitOfWork`
- **Common:** `Result<T>`, `PagedResult<T>`

### Application Layer (Videx.Application)
- **DTOs:** Auth (Register, Login, AuthResponse), Business (Create, Update, Dto), Location, Video (Upload, Filter, Dto), Subscription
- **Service Interfaces:** `IAuthService`, `IBusinessService`, `IStoreLocationService`, `IVideoService`, `ISubscriptionService`, `IFileStorageService`, `IPaymentService`
- **AutoMapper Profiles:** Business, Video, Location, Subscription
- **Dependency Injection:** `AddApplication()` extension

### Infrastructure Layer (Videx.Infrastructure)
- **`ApplicationDbContext`** — EF Core + ASP.NET Identity
- **`Repository<T>`** — Generic repository pattern
- **`UnitOfWork`** — Transaction support
- **Services:** `AuthService`, `BusinessService`, `StoreLocationService`, `VideoService`, `SubscriptionService`, `LocalFileStorageService`, `JwtTokenService`
- **Dependency Injection:** `AddInfrastructure()` extension

### API Layer (Videx.API)
- **Controllers:** `AuthController`, `BusinessController`, `StoreLocationController`, `VideoController`, `SubscriptionController`
- **Middleware:** `ExceptionMiddleware` (global error handling)
- **`DatabaseSeeder`** — Seeds roles + admin user on startup
- **Swagger** with JWT Bearer support
- **Serilog** logging (console + file)
- **CORS** configured for Vue.js frontend (localhost:5173)

### Frontend (Vue.js 3 + Bootstrap 5)
- Vite-based Vue 3 SPA
- Vue Router 4 with route guards
- Pinia state management
- Axios API client with JWT interceptors
- Bootstrap 5 + Bootstrap Icons
- Views: Home, Login, Register, Browse Videos, Businesses, Business Detail, Video Watch
- Dashboard: Overview, Business Profile, Locations, Videos, Subscription
- Components: NavBar, Footer, VideoCard, VideoPlayerModal, VideoFilterBar

### Unit Tests
- **Domain.Tests (5 tests):** `Result<T>`, `PagedResult<T>`, `Business` entity defaults
- **Application.Tests (4 tests):** `BusinessService`, `VideoService` using Moq + FluentAssertions
- **Total:** 9 tests, all passing

---

## Architecture Decisions

| Decision | Choice | Reason |
|---|---|---|
| Pattern | Clean Architecture | Separation of concerns, testability |
| ORM | EF Core 9 + Identity | Native .NET, migrations, role management |
| Auth | JWT Bearer + In-memory refresh | Stateless, scalable |
| Storage | Abstracted via IFileStorageService | Swap local → Azure Blob easily |
| Mapping | AutoMapper 14 | Reduces boilerplate |
| Validation | FluentValidation | Declarative, testable |
| Logging | Serilog | Structured logging, multiple sinks |
| Error Handling | Global ExceptionMiddleware | Consistent error responses |
| Repository | Generic + UoW | Decouples data access |
| Frontend | Vue 3 + Pinia + Bootstrap | Modern, reactive, well-supported |

---

## Database Schema

```
ApplicationUsers (Identity)
├── Business (1:1 with BusinessOwner)
│   ├── StoreLocations (1:N)
│   │   └── Videos (N:1 optional)
│   ├── Videos (1:N)
│   └── Subscriptions (1:N)
│       └── Payments (1:N)
└── Subscriptions (1:N via User)
```

---

## Known Issues

1. **Refresh token** — Currently in-memory; should be stored in DB for production
2. **Video processing** — No transcoding yet; files stored as-is
3. **PayPal integration** — IPaymentService interface exists, implementation pending (Sprint 6)
4. **Email confirmation** — Disabled for development; enable in production

---

## Next Steps (Sprint 2)

- Complete JWT refresh token flow with DB persistence
- Add FluentValidation validators for all DTOs
- Integration tests for Auth endpoints
- Admin panel foundation
- Frontend auth flow testing

---

## Demo Instructions

### Prerequisites
- .NET 9 SDK
- SQL Server LocalDB (included with Visual Studio) or SQL Server Express
- Node.js 18+

### Run the API
```bash
cd C:\Repositories\Videx
dotnet run --project src/Videx.API
# API: http://localhost:5000
# Swagger: http://localhost:5000/swagger
```

### Run the Frontend
```bash
cd C:\Repositories\Videx\frontend
npm run dev
# UI: http://localhost:5173
```

### Run Tests
```bash
cd C:\Repositories\Videx
dotnet test
```

### Default Admin Credentials
- Email: `admin@videx.com`
- Password: `Admin@Videx123!`

### Example Scenarios
1. Register as BusinessOwner → Create business → Add locations → Upload video
2. Register as Client → Browse videos → Filter by date/location → Watch video
3. Login as Admin → View all businesses

---

## Sprint Metrics
- Stories completed: 8/8
- Tests passing: 9/9
- Build errors: 0
- Sprint velocity: High
