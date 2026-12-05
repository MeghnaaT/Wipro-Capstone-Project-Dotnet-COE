# XYZ Events Management System

An individual Wipro COE .NET Full Stack Capstone Project built with **ASP.NET Core Web API (.NET 10 LTS)**, **Clean Architecture**, **Entity Framework Core**, **Microsoft SQL Server 2025**, **ASP.NET Core Identity + JWT**, **React.js (Vite)**, **Recharts**, **xUnit**, and **GitHub Actions CI**.

---

## Technology Stack

- **Backend:** ASP.NET Core Web API (`.NET 10.0`), C#
- **Architecture:** Clean Architecture (`Domain`, `Application`, `Infrastructure`, `API`, `Tests`)
- **Database:** Microsoft SQL Server 2025 (`XYZEventsDb`) + Entity Framework Core 10
- **Authentication:** ASP.NET Core Identity + JWT Bearer (`Super Admin`, `Event Organiser`, `Participant`)
- **Frontend:** React 19, Vite 8, React Router, Axios, Lucide React, Recharts
- **Testing:** xUnit (`22` automated unit & integration tests)
- **CI:** GitHub Actions (`.github/workflows/ci.yml`)

---

## Local Setup Instructions

### 1. Configure .NET User Secrets (Development)
```powershell
cd backend/XYZEvents.API
dotnet user-secrets set "JwtSettings:SecretKey" "YOUR_32_PLUS_CHAR_SECRET_KEY"
dotnet user-secrets set "SuperAdmin:Email" "superadmin@xyzevents.local"
dotnet user-secrets set "SuperAdmin:Password" "YourStrongPassword@2026!"
```

### 2. Apply Database Migrations & Run Backend
```powershell
cd backend
dotnet ef database update --project XYZEvents.Infrastructure --startup-project XYZEvents.API
dotnet run --project XYZEvents.API
```
- API runs on `http://localhost:5178`
- Swagger UI: `http://localhost:5178/swagger`
- Health Check: `http://localhost:5178/health`

### 3. Run Frontend
```powershell
cd frontend/xyz-events-client
npm install
npm run dev
```
- Frontend runs on `http://localhost:5173`

### 4. Run Automated Tests
```powershell
cd backend
dotnet test --configuration Release
```

---

## Git Branching Strategy
- `main`: Production-ready stable branch
- `develop`: Active integration branch
- `feature/*`: Short-lived feature branches merged into `develop` via Pull Requests

---

## Documentation
- [Architecture](docs/Architecture.md)
- [Database Design](docs/DatabaseDesign.md)
- [API Documentation](docs/API_Documentation.md)
- [Testing & Security Audit](TESTING.md)
- [GitHub Actions CI](docs/GitHub_Actions.md)
- [Development Plan](DEVELOPMENT_PLAN.md)
- [Project Status](PROJECT_STATUS.md)

---

## Future Roadmap
- **Azure Cloud Deployment** (App Service, Azure SQL Database, Key Vault) is planned as a future phase and is intentionally not implemented yet.
