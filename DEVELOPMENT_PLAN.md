# XYZ Events Management System — Development Plan

**Project Type:** Individual Wipro COE .NET Full Stack Capstone Project  
**Workspace:** `e:\meghna\wipro_capstone_project`  
**Last Updated:** 2026-12-06  

---

## 1. Proposed Architecture

The application follows **Clean Architecture** on the backend paired with a decoupled **React.js Single-Page Application (SPA)** frontend communicating over RESTful JSON APIs secured with **JWT Bearer Authentication**.

```text
+-------------------------------------------------------------------+
|                     Frontend (React.js SPA)                       |
|            JavaScript (ES6+), HTML5, CSS3, React Router           |
+---------------------------------+---------------------------------+
                                  | HTTPS / REST (JSON + JWT)
                                  v
+-------------------------------------------------------------------+
|                   XYZEvents.API (Presentation)                    |
|   Controllers, Auth/JWT Setup, Middleware, Swagger/OpenAPI, DI    |
+---------------------------------+---------------------------------+
                                  |
                                  v
+-------------------------------------------------------------------+
|                 XYZEvents.Application (Use Cases)                 |
|  DTOs, Service Interfaces & Implementations, Validators, Mapping  |
+---------------------------------+---------------------------------+
          ^                                               ^
          | implements                                    | uses
+---------+-----------------------+   +-------------------+---------+
|   XYZEvents.Infrastructure      |   |      XYZEvents.Domain       |
| EF Core DbContext, Identity,    |-->| Entities, Enums, ValueObjs, |
| Repositories, SQL Server, Seed  |   | Domain Exceptions, Rules    |
+---------------------------------+   +-----------------------------+
```

### Architectural Principles
- **Dependency Rule:** `XYZEvents.Domain` has zero external NuGet or project dependencies. `XYZEvents.Application` depends only on `Domain`. `XYZEvents.Infrastructure` depends on `Application` and `Domain`. `XYZEvents.API` wires all layers together via Dependency Injection.
- **Authentication & Authorization:** ASP.NET Core Identity manages users and roles (`Admin`, `Organizer`, `Attendee`). Login/registration endpoints issue signed JWT access tokens with role claims.
- **Validation & Error Handling:** Centralized exception-handling middleware returning consistent RFC 7807 `ProblemDetails` responses.
- **Testing:** `XYZEvents.UnitTests` tests Domain rules and Application services in isolation; `XYZEvents.IntegrationTests` tests API endpoints end-to-end.
- **CI/CD Scope:** GitHub Actions CI pipeline for automated backend build, xUnit test execution, and frontend build. **No Azure deployment or Azure resources are included.**

---

## 2. Technology Versions

Based on the verified local development environment:

| Component | Technology | Verified / Target Version | Notes |
|---|---|---|---|
| **Backend Runtime / SDK** | .NET SDK | **10.0.404 (`net10.0` LTS)** | **.NET 9 SDK is not installed** on this machine. `.NET 10` (`10.0.404`) is the installed SDK and is the latest Long-Term Support (LTS) release, making it the appropriate target framework. |
| **Backend Web Framework** | ASP.NET Core Web API | `10.0` | Built-in OpenAPI / Swagger, Identity, JWT Bearer |
| **ORM** | Entity Framework Core | `10.0.x` | Code-First migrations targeting SQL Server |
| **Authentication** | ASP.NET Core Identity + JWT | `10.0.x` | Role-based access control (`Admin`, `Organizer`, `Attendee`) |
| **Database** | Microsoft SQL Server | **SQL Server 2025 (RTM) 17.0.1000.7** | Standard Developer Edition (64-bit), default instance `MSSQLSERVER` on `localhost` |
| **Frontend Runtime** | Node.js / npm | **Node `v24.12.0` / npm `11.6.2`** | Verified installed |
| **Frontend Framework** | React.js (Vite) | React `19.x` (JavaScript, HTML5, CSS3) | Decoupled SPA in `frontend/` |
| **Testing** | xUnit | `2.9.x` | `XYZEvents.UnitTests` & `XYZEvents.IntegrationTests` |
| **IDE / Editor** | Visual Studio Code | `1.107.1` | Visual Studio IDE and SSMS are not installed |
| **Version Control** | Git | `2.53.0.windows.1` | Configured globally |
| **CI** | GitHub Actions | `ubuntu-latest` / `windows-latest` | Automated build & test workflow |

---

## 3. Folder Structure

```text
wipro_capstone_project/
├── .github/
│   └── workflows/
│       └── ci.yml
├── backend/
│   ├── XYZEvents.sln
│   ├── src/
│   │   ├── XYZEvents.Domain/
│   │   │   ├── Common/
│   │   │   ├── Entities/
│   │   │   ├── Enums/
│   │   │   └── Exceptions/
│   │   ├── XYZEvents.Application/
│   │   │   ├── Common/
│   │   │   ├── DTOs/
│   │   │   ├── Interfaces/
│   │   │   └── Services/
│   │   ├── XYZEvents.Infrastructure/
│   │   │   ├── Data/
│   │   │   │   ├── Configurations/
│   │   │   │   ├── Migrations/
│   │   │   │   └── ApplicationDbContext.cs
│   │   │   ├── Identity/
│   │   │   ├── Repositories/
│   │   │   └── DependencyInjection.cs
│   │   └── XYZEvents.API/
│   │       ├── Controllers/
│   │       ├── Middleware/
│   │       ├── appsettings.json
│   │       ├── appsettings.Development.json
│   │       └── Program.cs
│   └── tests/
│       ├── XYZEvents.UnitTests/
│       └── XYZEvents.IntegrationTests/
├── frontend/
│   ├── public/
│   ├── src/
│   │   ├── api/
│   │   ├── components/
│   │   ├── context/
│   │   ├── pages/
│   │   ├── routes/
│   │   ├── styles/
│   │   ├── App.jsx
│   │   └── main.jsx
│   ├── index.html
│   └── package.json
├── .gitignore
├── DEVELOPMENT_PLAN.md
├── PROJECT_STATUS.md
└── README.md
```

---

## 4. Database Design Overview

Database Name: `XYZEventsDb` (hosted on local SQL Server `MSSQLSERVER` instance).

### Core Entities & Tables

1. **`AspNetUsers` (`ApplicationUser : IdentityUser<Guid>`)**
   - `Id` (PK, `uniqueidentifier`), `FullName` (`nvarchar(150)`), `Email`, `UserName`, `PasswordHash`, `CreatedAt`, `IsActive`
2. **`AspNetRoles` (`IdentityRole<Guid>`)**
   - Seeded roles: `Admin`, `Organizer`, `Attendee`
3. **`Categories`**
   - `Id` (PK, `uniqueidentifier`), `Name` (`nvarchar(100)`, unique), `Description` (`nvarchar(500)`), `CreatedAt`
4. **`Venues`**
   - `Id` (PK, `uniqueidentifier`), `Name` (`nvarchar(150)`), `Address` (`nvarchar(250)`), `City` (`nvarchar(100)`), `Capacity` (`int`), `CreatedAt`
5. **`Events`**
   - `Id` (PK, `uniqueidentifier`), `Title` (`nvarchar(200)`), `Description` (`nvarchar(max)`), `StartDateTime` (`datetime2`), `EndDateTime` (`datetime2`), `TicketPrice` (`decimal(18,2)`), `MaxCapacity` (`int`), `Status` (`int` enum: `Draft`, `Published`, `Cancelled`, `Completed`), `CategoryId` (FK -> `Categories`), `VenueId` (FK -> `Venues`), `OrganizerId` (FK -> `AspNetUsers`), `RowVersion` (`rowversion` for optimistic concurrency), `CreatedAt`, `UpdatedAt`
6. **`Registrations`**
   - `Id` (PK, `uniqueidentifier`), `EventId` (FK -> `Events`), `UserId` (FK -> `AspNetUsers`), `TicketCode` (`nvarchar(50)`, unique index), `Quantity` (`int`), `TotalAmount` (`decimal(18,2)`), `Status` (`int` enum: `Confirmed`, `Cancelled`, `CheckedIn`), `RegisteredAt`

### Key Relationships & Constraints
- One `Category` -> Many `Events` (`Restrict` delete)
- One `Venue` -> Many `Events` (`Restrict` delete)
- One `ApplicationUser` (Organizer) -> Many `Events` (`Restrict` delete)
- One `Event` -> Many `Registrations` (`Cascade` or `Restrict` delete)
- One `ApplicationUser` (Attendee) -> Many `Registrations` (`Restrict` delete)
- `Event.MaxCapacity` must not exceed `Venue.Capacity` (enforced in Application/Domain layer).

---

## 5. Development Phases

| Phase | Scope | Key Deliverables |
|---|---|---|
| **Phase 0** | Environment Inspection & Planning | Environment report, `DEVELOPMENT_PLAN.md`, `PROJECT_STATUS.md` |
| **Phase 1** | Solution & Repo Scaffolding | `.gitignore`, Git init, Clean Architecture `.sln` & 6 projects, React Vite app |
| **Phase 2** | Domain & Data Layer | Domain entities/enums, `ApplicationDbContext`, Fluent configurations, initial EF Core migration to SQL Server |
| **Phase 3** | Identity & JWT Authentication | `AuthController` (Register, Login, Profile), JWT token service, Role seeding |
| **Phase 4** | Core API Endpoints | CRUD & business logic for Categories, Venues, Events, Registrations, Dashboard stats, `ProblemDetails` middleware, Swagger |
| **Phase 5** | Backend Testing | xUnit unit tests (Domain & Services) + Integration tests (`WebApplicationFactory`) |
| **Phase 6** | Frontend Implementation | Auth pages, Event listing/search/details, Ticket registration, Organizer & Admin dashboards |
| **Phase 7** | CI & Final Verification | GitHub Actions workflow (`ci.yml`), end-to-end verification, `README.md` |

---

## 6. Dependencies

### Backend NuGet Packages (Minimal Set)
- `XYZEvents.Domain`: *None*
- `XYZEvents.Application`:
  - `Microsoft.Extensions.DependencyInjection.Abstractions` (optional/minimal)
- `XYZEvents.Infrastructure`:
  - `Microsoft.EntityFrameworkCore.SqlServer` (`10.0.x`)
  - `Microsoft.EntityFrameworkCore.Tools` (`10.0.x`)
  - `Microsoft.AspNetCore.Identity.EntityFrameworkCore` (`10.0.x`)
- `XYZEvents.API`:
  - `Microsoft.AspNetCore.Authentication.JwtBearer` (`10.0.x`)
  - `Microsoft.EntityFrameworkCore.Design` (`10.0.x`)
  - `Swashbuckle.AspNetCore` (or built-in `Microsoft.AspNetCore.OpenApi`)
- `XYZEvents.UnitTests` & `XYZEvents.IntegrationTests`:
  - `xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`
  - `Moq` (or `NSubstitute`)
  - `Microsoft.AspNetCore.Mvc.Testing`
  - `Microsoft.EntityFrameworkCore.InMemory` (or SQLite/SQL Server test DB)

### Frontend npm Packages (Minimal Set)
- `react`, `react-dom`
- `react-router-dom`
- `axios` (or native `fetch` wrapper)
- `vite`, `@vitejs/plugin-react` (devDependencies)

### CLI Tools Needed Later
- `dotnet-ef` (`dotnet tool install --global dotnet-ef`) — not currently installed.

---

## 7. Potential Technical Risks & Mitigations

| Risk | Impact | Mitigation |
|---|---|---|
| **PowerShell Execution Policy blocks `npm.ps1`** | `npm` commands fail in default PowerShell | Run `npm.cmd` / `cmd /c npm` or set `Set-ExecutionPolicy RemoteSigned -Scope CurrentUser`. |
| **SQL Server ODBC 18 / SqlClient TLS validation** | Local DB connection fails with untrusted certificate error | Include `TrustServerCertificate=True;` in local development connection string in `appsettings.Development.json`. |
| **`dotnet-ef` global tool missing** | Cannot run `dotnet ef migrations` until installed | Install `dotnet-ef` global tool during Phase 2 or use `Microsoft.EntityFrameworkCore.Design`. |
| **Concurrent Event Registrations (Overbooking)** | Two attendees book the last seats simultaneously | Use database transactions + `RowVersion` optimistic concurrency check on `Event` / capacity calculation. |
| **No Visual Studio IDE or SSMS installed** | Cannot use VS `.sln` GUI or SSMS GUI | Use VS Code (`1.107.1`) with C# Dev Kit / SQL Server extension, `dotnet` CLI, and `sqlcmd`. |
| **`.NET 10` package compatibility** | Some third-party NuGet packages may lag behind `.NET 10` | Prefer first-party `Microsoft.*` `10.0.x` packages and minimal third-party dependencies. |
