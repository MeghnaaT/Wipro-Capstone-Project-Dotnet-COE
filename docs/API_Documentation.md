# API Documentation — XYZ Events Management System

Base URL (Development): `http://localhost:5178/api`  
Swagger UI: `http://localhost:5178/swagger`  
Health Check: `GET /health`

---

## 1. Authentication & Users (`/api/auth`)
| Method | Endpoint | Access | Description |
|---|---|---|---|
| `POST` | `/api/auth/register` | Public | Register a new `Participant` account and return JWT |
| `POST` | `/api/auth/login` | Public | Authenticate user and return JWT |
| `GET` | `/api/auth/profile` | Authenticated | Get current user profile |
| `PUT` | `/api/auth/profile` | Authenticated | Update current user profile |
| `POST` | `/api/auth/forgot-password` | Public | Request password reset token |
| `POST` | `/api/auth/reset-password` | Public | Reset password using token |
| `POST` | `/api/auth/logout` | Authenticated | Client-side token logout confirmation |
| `GET` | `/api/auth/users` | `Super Admin` | List all users |
| `PUT` | `/api/auth/users/{userId}/role` | `Super Admin` | Assign user role |
| `PATCH` | `/api/auth/users/{userId}/status?isActive=true|false` | `Super Admin` | Activate or deactivate user account |

## 2. Categories (`/api/categories`)
| Method | Endpoint | Access | Description |
|---|---|---|---|
| `GET` | `/api/categories` | Public | List active event categories |
| `POST` | `/api/categories` | `Super Admin` | Create a new category |

## 3. Events (`/api/events`)
| Method | Endpoint | Access | Description |
|---|---|---|---|
| `GET` | `/api/events` | Public | Paginated published events (search, category, date, sort) |
| `GET` | `/api/events/manage` | `Super Admin`, `Event Organiser` | List all events (Admin) or own events (Organiser) |
| `GET` | `/api/events/{id}` | Public (Published) / Owner & Admin (Draft) | Event details with live `availableCapacity` |
| `POST` | `/api/events` | `Super Admin`, `Event Organiser` | Create draft event |
| `PUT` | `/api/events/{id}` | `Super Admin` or Owner | Update event |
| `DELETE` | `/api/events/{id}` | `Super Admin` or Owner | Delete event (blocked if bookings exist) |
| `PATCH` | `/api/events/{id}/publish` | `Super Admin` or Owner | Publish draft event |
| `PATCH` | `/api/events/{id}/cancel` | `Super Admin` or Owner | Cancel event & notify booked participants |

## 4. Bookings & Attendance (`/api/bookings`)
| Method | Endpoint | Access | Description |
|---|---|---|---|
| `POST` | `/api/bookings` | `Participant` | Book published event (Confirmed or Waitlisted) |
| `GET` | `/api/bookings/my` | Authenticated | Current participant's bookings |
| `GET` | `/api/bookings/all` | `Super Admin` | All bookings across platform |
| `GET` | `/api/bookings/{id}` | Owner / Organiser / Admin | Get booking details |
| `PATCH` | `/api/bookings/{id}/cancel` | Owner / `Super Admin` | Cancel booking & trigger FIFO waitlist promotion |
| `GET` | `/api/bookings/event/{eventId}/participants` | `Super Admin` or Event Owner | List event participants |
| `PATCH` | `/api/bookings/{id}/attendance` | `Super Admin` or Event Owner | Mark `Attended` or `NoShow` |

## 5. Notifications (`/api/notifications`)
| Method | Endpoint | Access | Description |
|---|---|---|---|
| `GET` | `/api/notifications/my` | Authenticated | Get current user's notifications |
| `PATCH` | `/api/notifications/{id}/read` | Authenticated | Mark notification as read |
| `PATCH` | `/api/notifications/read-all` | Authenticated | Mark all notifications as read |
| `POST` | `/api/notifications/send-reminders/{eventId}` | `Super Admin` or Event Owner | Send in-app reminders to confirmed participants |

## 6. Dashboards & Reports (`/api/reports`)
| Method | Endpoint | Access | Description |
|---|---|---|---|
| `GET` | `/api/reports/admin-dashboard` | `Super Admin` | Admin metrics, charts, and recent activity |
| `GET` | `/api/reports/organiser-dashboard` | `Super Admin`, `Event Organiser` | Organiser metrics and charts |
| `GET` | `/api/reports/participant-dashboard` | Authenticated | Participant upcoming bookings and activity |
| `GET` | `/api/reports/detailed` | `Super Admin`, `Event Organiser` | Filtered participant/booking/attendance report |
| `GET` | `/api/reports/export-csv` | `Super Admin`, `Event Organiser` | Download CSV report |
