# Videx — SaaS Video Monitoring Platform

A multi-tenant SaaS platform for business video surveillance and monitoring.

## Quick Start

```bash
# Backend
dotnet run --project src/Videx.API
# → http://localhost:5000/swagger

# Frontend
cd frontend && npm install && npm run dev
# → http://localhost:5173
```

## Tech Stack

- **Backend:** .NET 9, ASP.NET Core, EF Core, SQL Server, JWT
- **Frontend:** Vue 3, Vite, Bootstrap 5, Pinia, Vue Router
- **Testing:** xUnit, Moq, FluentAssertions

## Roles

| Role | Access |
|---|---|
| Admin | Full platform access |
| BusinessOwner | Dashboard, upload videos, manage locations |
| Client | Browse and watch videos |

## Default Admin
- Email: `admin@videx.com`
- Password: `Admin@Videx123!`

## Documentation

- [Architecture](docs/ARCHITECTURE.md)
- [Deployment Guide](docs/DEPLOYMENT.md)
- [Sprint 1 Document](docs/sprint1/SPRINT1_DOCUMENT.md)

## API Endpoints

| Method | Route | Auth | Description |
|---|---|---|---|
| POST | `/api/v1/auth/register` | None | Register user |
| POST | `/api/v1/auth/login` | None | Login |
| GET | `/api/v1/business` | None | List businesses |
| POST | `/api/v1/business` | BusinessOwner | Create business |
| GET | `/api/v1/video` | None | Browse/filter videos |
| POST | `/api/v1/video/upload` | BusinessOwner | Upload video |
| GET | `/api/v1/businesses/{id}/locations` | None | List locations |
| POST | `/api/v1/subscription` | Auth | Subscribe |
