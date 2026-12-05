# Database Design — XYZEventsDb (SQL Server 2025)

## 1. Tables & Key Columns

| Table | Primary Key | Key Columns | Constraints & Indexes |
|---|---|---|---|
| **AspNetUsers** | `Id` (`uniqueidentifier`) | `FirstName`, `LastName`, `Email`, `PasswordHash`, `Role`, `IsActive`, `CreatedAt` | Unique `Email`, Index `Role` |
| **AspNetRoles** | `Id` (`uniqueidentifier`) | `Name` (`Super Admin`, `Event Organiser`, `Participant`) | Unique `NormalizedName` |
| **EventCategories** | `Id` (`uniqueidentifier`) | `Name`, `Description`, `IconName`, `IsActive` | Unique `Name` |
| **Events** | `Id` (`uniqueidentifier`) | `Title`, `Description`, `CategoryId` (FK), `OrganizerId` (FK), `Location`, `EventDate`, `StartTime`, `EndTime`, `RegistrationStartDate`, `RegistrationEndDate`, `TicketPrice`, `TotalCapacity`, `Status`, `RowVersion` | `CK_Events_Times` (`EndTime > StartTime`), `CK_Events_RegistrationDates`, `CK_Events_TicketPrice`, `CK_Events_TotalCapacity`; Indexes on `EventDate`, `Title`, `Status`, `(CategoryId, Status)` |
| **Bookings** | `Id` (`uniqueidentifier`) | `EventId` (FK), `ParticipantId` (FK), `BookingReference`, `TicketQuantity`, `TotalAmount`, `Status`, `BookingDate`, `CancellationDate` | Unique `BookingReference`; Filtered Unique Index `IX_Bookings_EventId_ParticipantId_Active` (`WHERE [Status] IN (1, 2, 4)`); `CK_Bookings_TicketQuantity`, `CK_Bookings_TotalAmount`; Index `(EventId, Status, BookingDate)` |
| **Notifications** | `Id` (`uniqueidentifier`) | `UserId` (FK), `EventId` (nullable FK), `Title`, `Message`, `Type`, `IsRead`, `ReadAt` | Index `(UserId, IsRead)` |
| **EventAttendances** | `Id` (`uniqueidentifier`) | `EventId` (FK), `UserId` (FK), `BookingId` (FK), `CheckInCode`, `IsCheckedIn`, `CheckedInAt`, `VerifiedByUserId` (FK) | Unique `BookingId`, Unique `CheckInCode`, Index `(EventId, IsCheckedIn)` |

---

## 2. Delete Behaviours & Integrity
- `Events -> EventCategories` & `Events -> Organizer`: `Restrict`
- `Bookings -> Events` & `Bookings -> Participant`: `Restrict`
- `EventAttendances -> Bookings/Events/User`: `Restrict`; `VerifiedByUser`: `NoAction` (prevents SQL Server multiple-cascade-path conflicts)
- `Notifications -> User`: `Cascade`; `Notifications -> Event`: `SetNull`

---

## 3. EF Core Migrations Applied
1. `InitialCreate`
2. `AddEventManagementFields`
3. `UpdateBookingManagement`
