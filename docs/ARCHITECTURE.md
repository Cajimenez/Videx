# Videx — System Architecture

## Overview

Videx is a multi-tenant SaaS platform built on Clean Architecture principles with the following layers:

```
┌─────────────────────────────────────────────────────────┐
│                     Videx.API                           │
│  (Controllers, Middleware, Program.cs, Seeders)         │
├─────────────────────────────────────────────────────────┤
│                  Videx.Application                      │
│  (DTOs, Interfaces, Use Cases, Mappings, Validators)    │
├─────────────────────────────────────────────────────────┤
│                 Videx.Infrastructure                    │
│  (EF Core, Repositories, Services, File Storage)       │
├─────────────────────────────────────────────────────────┤
│                   Videx.Domain                          │
│  (Entities, Enums, Interfaces, Common)                  │
└─────────────────────────────────────────────────────────┘
```

### Dependency Rule
Outer layers depend on inner layers. Domain has no external dependencies.

## Key Design Patterns

### Repository + Unit of Work
- `IRepository<T>` — generic CRUD + query access
- `IUnitOfWork` — transaction coordination, repository factory

### Result Pattern
- `Result<T>` — typed success/failure without exceptions for business logic
- `PagedResult<T>` — standardized pagination

### Service Layer
- All business logic lives in Application Services
- Infrastructure implements Application interfaces (DIP)

### File Storage Abstraction
```csharp
public interface IFileStorageService {
  Task<string> UploadVideoAsync(IFormFile file, string folder, ...);
  string GetPublicUrl(string filePath);
}
// Local implementation: LocalFileStorageService
// Azure implementation: AzureBlobStorageService (Sprint 8)
```

## Authentication & Authorization

```
POST /api/v1/auth/register → creates user + assigns role → returns JWT
POST /api/v1/auth/login    → validates credentials → returns JWT

JWT Claims:
- sub: userId
- email: user email
- role: Admin | BusinessOwner | Client
- firstName, lastName

Role-based endpoints:
[Authorize(Roles = "BusinessOwner")] → dashboard, upload, manage
[Authorize(Roles = "Admin")]          → admin panel
[AllowAnonymous]                      → browse, watch
```

## API Versioning
All routes prefixed with `/api/v1/`. Future versions: `/api/v2/`.

## Database Design

| Table | Purpose |
|---|---|
| AspNetUsers | Identity users (all roles) |
| AspNetRoles | Admin, BusinessOwner, Client |
| Businesses | Business profiles (1 per owner) |
| StoreLocations | Physical locations per business |
| Videos | Video metadata + storage paths |
| Subscriptions | Monthly billing records |
| Payments | Payment transaction history |

## Frontend Architecture

```
frontend/src/
├── api/          — Axios API clients per resource
├── stores/       — Pinia stores (auth, business, video)
├── router/       — Vue Router with auth guards
├── views/
│   ├── auth/     — Login, Register
│   ├── client/   — Browse, BusinessDetail, VideoWatch
│   └── owner/    — Dashboard, Profile, Locations, Videos, Subscription
└── components/
    ├── layout/   — Navbar, Footer
    ├── video/    — VideoCard, VideoPlayerModal
    └── filters/  — VideoFilterBar
```

## Security

1. JWT with short expiry (60 min) + refresh tokens
2. Role-based authorization on all sensitive endpoints
3. Soft deletes (IsDeleted flag) — no data loss
4. Global query filters exclude soft-deleted records
5. Owner validation on all mutations (user can only modify own data)
6. File upload size limits (500 MB video, configured)
7. CORS restricted to known frontend origins
8. Input validation via FluentValidation

## Scalability Considerations

1. **Pagination** — All list endpoints return `PagedResult<T>`
2. **Async/await** — All I/O operations are async
3. **File storage abstraction** — Swap local → Azure Blob → CDN
4. **Database** — EF Core + SQL Server; ready for read replicas
5. **Stateless API** — JWT enables horizontal scaling
6. **Video streaming** — URL-based; CDN-ready
