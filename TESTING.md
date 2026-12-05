# XYZ Events Management System — Testing & Quality Audit Report

**Last Executed:** 2026-12-06  
**Backend Framework:** .NET 10 (`net10.0`), xUnit `2.9.3`, `WebApplicationFactory<Program>`  
**Frontend Framework:** React 19 + Vite `8.4.1`  
**Database:** Microsoft SQL Server 2025 (`XYZEventsDb`)  

---

## 1. Automated Backend Test Suite (`dotnet test`)

**Result:** `Passed! - Failed: 0, Passed: 22, Skipped: 0, Total: 22`

### A. Foundation & Model Tests (`Phase1FoundationTests.cs`)
| Test Case | Scope | Result |
|---|---|---|
| `DomainEnums_ShouldHaveExpectedValues` | `UserRole`, `EventStatus`, `BookingStatus`, `NotificationType` | **Passed** |
| `ApplicationDbContext_ShouldBuildModel_WithAllExpectedEntityTypes` | EF Core DbContext model & entity configurations | **Passed** |

### B. Authentication, JWT, User Management & Security (`AuthIntegrationTests.cs`)
| Test Case | Scope | Result |
|---|---|---|
| `Register_ShouldCreateParticipantAndReturnValidJwt` | Public registration, `Participant` assignment, JWT claims | **Passed** |
| `Register_DuplicateEmail_ShouldReturnConflict` | Duplicate email rejection (`409 Conflict`) | **Passed** |
| `Login_ValidCredentials_ShouldReturnJwt` | Valid login & JWT issuance | **Passed** |
| `Login_InvalidCredentials_ShouldReturnUnauthorized` | Invalid password/email (`401 Unauthorized`) | **Passed** |
| `Profile_WithoutToken_ShouldReturnUnauthorized` | Protected endpoint unauthenticated access (`401`) | **Passed** |
| `Profile_WithValidJwt_ShouldGetAndUpdateProfile` | JWT validation, profile GET/PUT, logout | **Passed** |
| `RoleRestrictions_ParticipantCannotManageRoles_SuperAdminCan` | `403 Forbidden` for Participant vs `200 OK` for Super Admin | **Passed** |
| `PasswordReset_GenerateTokenAndResetPassword_ShouldAllowLoginWithNewPassword` | Reset token generation & validation | **Passed** |
| `UserManagement_DeactivateAndReactivateUser_ShouldControlLogin` | Super Admin user status toggle & login blocking | **Passed** |
| `Security_PublicRegistration_CannotEscalateRole` | Ignores `"role": "Super Admin"` on public register | **Passed** |

### C. Event Management (`EventIntegrationTests.cs`)
| Test Case | Scope | Result |
|---|---|---|
| `Organiser_CreateEditPublishCancelDelete_LifecycleWorks` | Full Event CRUD, Draft -> Published -> Cancelled -> Delete | **Passed** |
| `Authorization_ParticipantCannotMutate_OrganiserCannotEditOthersEvent_SuperAdminCan` | Ownership & role-based authorization (`403` vs `200`) | **Passed** |
| `Validation_InvalidTimesCapacityDatesAndPastPublish_ShouldFail` | Time order, positive capacity, registration dates, past event publish block | **Passed** |
| `ListPublishedEvents_FilterSearchSortAndPagination_ShouldWork` | Search, category filter, sorting, pagination | **Passed** |
| `DomainRule_PastAndCancelledEventsCannotAcceptRegistrations` | Domain registration eligibility rules | **Passed** |

### D. Booking Management & Concurrency (`BookingIntegrationTests.cs`)
| Test Case | Scope | Result |
|---|---|---|
| `NormalBooking_And_DuplicateBooking_ShouldWorkAndEnforceUniqueness` | Booking creation, unique reference, `409 Conflict` duplicate prevention | **Passed** |
| `FullCapacity_WaitlistInsertion_Cancellation_And_FifoPromotion_ShouldWork` | Full capacity -> Waitlist -> Unauthorised cancel (`403`) -> Cancel -> FIFO promotion -> Attendance | **Passed** |
| `SimultaneousBookings_ShouldNeverExceedCapacity` | 5 concurrent bookings on capacity 2 -> 2 Confirmed, 3 Waitlisted | **Passed** |
| `InvalidRegistrationDates_And_CancelledEvent_ShouldRejectBookings` | Closed registration window (`400`) & cancelled event (`409`) | **Passed** |

### E. Dashboards, Reports & Notifications (`DashboardReportsNotificationsTests.cs`)
| Test Case | Scope | Result |
|---|---|---|
| `Dashboards_Reports_CsvExport_And_Notifications_ShouldWorkEndToEnd` | Admin/Organiser/Participant dashboards, detailed reports, CSV export, reminders, event cancellation notifications | **Passed** |

---

## 2. Frontend & Live SQL Server Verification

| Check | Command / Target | Result |
|---|---|---|
| **Frontend Production Build** | `npm run build` (`vite build`) | **Passed** (`dist/` built in `1.67s`, 0 errors) |
| **Backend Build** | `dotnet build` | **Passed** (`0 Error(s)`) |
| **SQL Server Migrations** | `InitialCreate`, `AddEventManagementFields`, `UpdateBookingManagement` | **Applied** to `XYZEventsDb` |
| **SQL Server Health Check** | `GET http://localhost:5178/health` | **200 OK** (`Healthy`) |
| **Live Admin Dashboard & CSV** | `POST /api/auth/login` -> `GET /api/reports/admin-dashboard`, `GET /api/reports/export-csv` | **200 OK** (`text/csv`) |
| **Live Frontend Dev Server** | `http://127.0.0.1:5173` + CORS `http://localhost:5173` -> `http://localhost:5178` | **200 OK** |

---

## 3. Security Audit Summary

| Area | Verification Result |
|---|---|
| **Password Storage** | ASP.NET Core Identity PBKDF2 hashing; strong password policy (`RequiredLength=8`, digit, upper, lower, symbol); account lockout enabled. |
| **JWT Configuration** | Secret key stored in `.NET User Secrets` (dev) / env vars (prod), minimum 32 chars enforced at startup; `ClockSkew = TimeSpan.Zero`, issuer/audience/signing key validated. |
| **Role Escalation** | `RegisterRequestDto` has no `Role` field; `AssignRole` & `SetUserActiveStatus` strictly require `Super Admin`. |
| **Broken Access Control** | Ownership checks enforced in `EventService`, `BookingService`, and `NotificationService` (`ForbiddenException` -> `403`). |
| **SQL Injection** | 100% EF Core parameterized LINQ queries; zero `FromSqlRaw` or `ExecuteSqlRaw` calls. |
| **CORS** | Restricted to configured `AllowedOrigins` (`http://localhost:5173`); no wildcard `AllowAnyOrigin`. |
| **Sensitive Data Exposure** | `GlobalExceptionHandler` hides exception details outside Development; `forgot-password` never returns reset tokens; `UserProfileDto` excludes `PasswordHash`. |
| **Concurrent Booking Integrity** | `BookingLockProvider` + SQL Server `IsolationLevel.Serializable` transactions + filtered unique index `IX_Bookings_EventId_ParticipantId_Active`. |
