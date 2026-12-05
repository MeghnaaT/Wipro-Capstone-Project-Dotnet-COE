# System Architecture — XYZ Events Management System

## 1. Clean Architecture Overview

The backend is structured into four core layers plus an automated test project inside `backend/`:

```text
XYZEvents.API (Controllers, Middleware, Swagger, JWT Auth, HealthChecks)
       │
       ▼
XYZEvents.Application (DTOs, Service Interfaces, Business Services)
       ▲
       │ implements
XYZEvents.Infrastructure (EF Core DbContext, SQL Server, Repositories, Identity, Locking)
       │
       ▼
XYZEvents.Domain (Entities, Enums, Domain Exceptions, Role Constants)
```

### Layer Responsibilities
- **XYZEvents.Domain:** Pure domain entities (`ApplicationUser`, `Event`, `EventCategory`, `Booking`, `Notification`, `EventAttendance`), enums (`UserRole`, `EventStatus`, `BookingStatus`, `NotificationType`), `RoleNames`, and `ForbiddenException`. Zero EF Core or ASP.NET Core web dependencies.
- **XYZEvents.Application:** Request/response DTOs, repository & service interfaces (`IEventService`, `ICategoryService`, `IBookingService`, `IAuthService`, `INotificationService`), and `EventService` / `CategoryService` business rules.
- **XYZEvents.Infrastructure:** `ApplicationDbContext`, Fluent API entity configurations, EF Core migrations, `DbSeeder`, `JwtTokenService`, `AuthService`, `BookingService` (with `BookingLockProvider` + SQL `Serializable` transactions), `NotificationService`, and repositories.
- **XYZEvents.API:** REST controllers (`AuthController`, `EventsController`, `CategoriesController`, `BookingsController`, `NotificationsController`, `ReportsController`), `GlobalExceptionHandler` (`IExceptionHandler` returning RFC 7807 `ProblemDetails`), Swagger/OpenAPI, CORS, and `/health`.
- **XYZEvents.Tests:** xUnit unit and `WebApplicationFactory<Program>` integration tests.

---

## 2. Frontend Architecture (`frontend/xyz-events-client/`)
- **Routing (`src/routes/AppRouter.jsx`):** Public routes (`MainLayout`) and role-protected routes (`ProtectedRoute` + `DashboardLayout`) for `Super Admin`, `Event Organiser`, and `Participant`.
- **State & Networking:** `AuthContext` + `ToastContext`, Axios client (`src/api/axiosClient.js`) with JWT Bearer request interceptor and `401` handling.
- **Visualization:** `Recharts` (`BarChart`, `LineChart`, `PieChart`) consuming live `/api/reports/*` endpoints.
