# Deployment Guide — Videx

## Local Development

### Prerequisites
- .NET 9 SDK: https://dotnet.microsoft.com/download
- SQL Server LocalDB (with Visual Studio) or SQL Server Express
- Node.js 18+ and npm
- Git

### Setup Steps

```bash
# 1. Clone / navigate
cd C:\Repositories\Videx

# 2. Restore packages
dotnet restore

# 3. Update appsettings if needed
# Edit src/Videx.API/appsettings.Development.json

# 4. Run API (auto-migrates and seeds on startup)
dotnet run --project src/Videx.API
# → http://localhost:5000
# → http://localhost:5000/swagger

# 5. Run frontend
cd frontend
npm install
npm run dev
# → http://localhost:5173

# 6. Run tests
cd ..
dotnet test
```

---

## Azure Deployment Architecture

### Recommended Azure Services

```
┌─────────────────────────────────────────────────────────────────┐
│                        AZURE ARCHITECTURE                       │
│                                                                 │
│  ┌──────────┐    ┌──────────────────┐    ┌──────────────────┐  │
│  │  Azure   │    │  App Service     │    │  Azure SQL       │  │
│  │  CDN     │◄───│  (API .NET 9)    │───►│  Database        │  │
│  │          │    │  B2 or P1v3      │    │  Standard S2     │  │
│  └──────────┘    └──────────────────┘    └──────────────────┘  │
│       │                   │                                     │
│  ┌──────────┐    ┌──────────────────┐                          │
│  │  Azure   │    │  Azure Blob      │                          │
│  │  Static  │    │  Storage         │                          │
│  │  Web App │    │  (Videos/Images) │                          │
│  │ (Vue.js) │    └──────────────────┘                          │
│  └──────────┘                                                   │
└─────────────────────────────────────────────────────────────────┘
```

### Component Details

| Component | Azure Service | Tier | Notes |
|---|---|---|---|
| Backend API | App Service | B2 ($13.14/mo) | Auto-scale ready |
| Database | Azure SQL | Standard S2 (50 DTU) | ~$15/mo |
| Video Storage | Blob Storage | Hot tier | ~$0.018/GB |
| Image Storage | Blob Storage | Hot tier | Shared with videos |
| Frontend | Static Web Apps | Free tier | Vue.js SPA |
| CDN | Azure CDN | Standard | ~$0.081/GB |
| Key Vault | Azure Key Vault | Standard | Secrets mgmt |

---

## Monthly Cost Estimation

### Minimum Viable (Development/Small)

| Service | Cost/Month |
|---|---|
| App Service B1 | $13.14 |
| Azure SQL Basic (5 DTU) | $4.99 |
| Blob Storage 100GB | $1.80 |
| Static Web Apps | $0.00 (Free) |
| **Total** | **~$20/month** |

### Production (Recommended)

| Service | Cost/Month |
|---|---|
| App Service B2 | $26.28 |
| Azure SQL S1 (20 DTU) | $30.06 |
| Blob Storage 1TB | $18.00 |
| Azure CDN 100GB | $8.10 |
| Static Web Apps | $0.00 (Free) |
| Azure Key Vault | $1.00 |
| Log Analytics | $5.00 |
| **Total** | **~$88/month** |

### Scale (High Traffic)

| Service | Cost/Month |
|---|---|
| App Service P1v3 (2x) | $138.70 |
| Azure SQL S3 (100 DTU) | $150.17 |
| Blob Storage 10TB | $180.00 |
| Azure CDN 1TB | $81.00 |
| Redis Cache C1 | $55.48 |
| **Total** | **~$605/month** |

---

## Cost Optimization Tips

1. **Use reserved instances** — 1-year commitment saves ~30% on App Service and SQL
2. **Blob lifecycle policies** — Move old videos to Cool/Archive tier ($0.01/GB vs $0.018/GB)
3. **CDN compression** — Enable gzip on CDN for JS/CSS
4. **SQL elastic pool** — If multiple databases, use elastic pool for better value
5. **Dev/staging** — Use consumption-based functions for non-prod environments

---

## Alternative Cheaper Options

| Platform | Estimated Cost | Notes |
|---|---|---|
| **Railway** | ~$20-40/mo | .NET + PostgreSQL, simpler |
| **Fly.io** | ~$15-30/mo | Docker containers, global |
| **Supabase + Vercel** | ~$25/mo | Postgres, Edge functions |
| **DigitalOcean** | ~$24/mo | App Platform + Managed DB |
| **Render** | ~$21/mo | Easy deploy, PostgreSQL |

---

## Azure Deployment Steps

### 1. Create Resources (Azure CLI)
```bash
# Login
az login

# Create resource group
az group create --name videx-rg --location eastus

# Create App Service plan
az appservice plan create --name videx-plan --resource-group videx-rg --sku B2 --is-linux

# Create Web App
az webapp create --name videx-api --resource-group videx-rg --plan videx-plan --runtime "DOTNET|9.0"

# Create SQL Server
az sql server create --name videx-sqlserver --resource-group videx-rg --location eastus \
  --admin-user videxadmin --admin-password "YourP@ssword123!"

# Create SQL Database
az sql db create --server videx-sqlserver --resource-group videx-rg \
  --name VidexDb --service-objective S1

# Create Storage Account
az storage account create --name videxstorage --resource-group videx-rg \
  --location eastus --sku Standard_LRS

# Create Blob Container
az storage container create --name videos --account-name videxstorage --public-access blob
az storage container create --name images --account-name videxstorage --public-access blob
```

### 2. Configure App Settings
```bash
az webapp config appsettings set --name videx-api --resource-group videx-rg --settings \
  "ConnectionStrings__DefaultConnection=<azure-sql-connection-string>" \
  "Jwt__SecretKey=<your-secret-key>" \
  "Jwt__Issuer=videx-api" \
  "Jwt__Audience=videx-app" \
  "Storage__Provider=AzureBlob" \
  "Storage__AzureBlobConnectionString=<blob-connection-string>"
```

### 3. Deploy API
```bash
cd C:\Repositories\Videx
dotnet publish src/Videx.API -c Release -o ./publish
cd publish
zip -r videx-api.zip .
az webapp deployment source config-zip --resource-group videx-rg --name videx-api --src videx-api.zip
```

### 4. Deploy Frontend
```bash
cd C:\Repositories\Videx\frontend
# Update .env.production
echo "VITE_API_URL=https://videx-api.azurewebsites.net" > .env.production
npm run build
az staticwebapp create --name videx-frontend --resource-group videx-rg \
  --source dist --branch main --app-location "/"
```

---

## Environment Variables Reference

| Variable | Description | Example |
|---|---|---|
| `ConnectionStrings__DefaultConnection` | SQL Server connection | `Server=...;Database=VidexDb;...` |
| `Jwt__SecretKey` | JWT signing key (min 32 chars) | `YourSuperSecretKey32CharMin!` |
| `Jwt__Issuer` | JWT issuer | `videx-api` |
| `Jwt__Audience` | JWT audience | `videx-app` |
| `Jwt__ExpiryMinutes` | Token lifetime | `60` |
| `Storage__LocalPath` | Local upload path | `wwwroot/uploads` |
| `Storage__BaseUrl` | Public base URL for files | `/uploads` |
| `VITE_API_URL` | Frontend API base URL | `http://localhost:5000` |
