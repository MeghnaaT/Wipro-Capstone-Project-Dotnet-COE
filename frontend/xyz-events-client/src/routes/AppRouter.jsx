import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { USER_ROLES } from '../utils/constants';
import MainLayout from '../layouts/MainLayout';
import DashboardLayout from '../layouts/DashboardLayout';
import ProtectedRoute from '../components/ProtectedRoute';

// Public Pages
import LandingPage from '../pages/public/LandingPage';
import LoginPage from '../pages/public/LoginPage';
import RegisterPage from '../pages/public/RegisterPage';
import ForgotPasswordPage from '../pages/public/ForgotPasswordPage';
import EventsListPage from '../pages/public/EventsListPage';
import EventDetailsPage from '../pages/public/EventDetailsPage';

// Participant Pages
import ParticipantDashboardPage from '../pages/participant/ParticipantDashboardPage';
import MyBookingsPage from '../pages/participant/MyBookingsPage';
import BookingHistoryPage from '../pages/participant/BookingHistoryPage';
import NotificationsPage from '../pages/participant/NotificationsPage';
import ProfilePage from '../pages/participant/ProfilePage';

// Organiser Pages
import OrganiserDashboardPage from '../pages/organiser/OrganiserDashboardPage';
import MyEventsPage from '../pages/organiser/MyEventsPage';
import EventFormPage from '../pages/organiser/EventFormPage';
import EventParticipantsPage from '../pages/organiser/EventParticipantsPage';
import OrganiserBookingsPage from '../pages/organiser/OrganiserBookingsPage';
import AttendancePage from '../pages/organiser/AttendancePage';

// Admin Pages
import AdminDashboardPage from '../pages/admin/AdminDashboardPage';
import UserManagementPage from '../pages/admin/UserManagementPage';
import RoleManagementPage from '../pages/admin/RoleManagementPage';
import BookingOverviewPage from '../pages/admin/BookingOverviewPage';
import AdminSettingsPage from '../pages/admin/AdminSettingsPage';

// Shared Reports
import ReportsPage from '../pages/shared/ReportsPage';

export default function AppRouter() {
  return (
    <BrowserRouter>
      <Routes>
        {/* Public Routes */}
        <Route element={<MainLayout />}>
          <Route path="/" element={<LandingPage />} />
          <Route path="/login" element={<LoginPage />} />
          <Route path="/register" element={<RegisterPage />} />
          <Route path="/forgot-password" element={<ForgotPasswordPage />} />
          <Route path="/events" element={<EventsListPage detailBasePath="/events" />} />
          <Route path="/events/:id" element={<EventDetailsPage backPath="/events" />} />
        </Route>

        {/* Super Admin Routes */}
        <Route element={<ProtectedRoute allowedRoles={[USER_ROLES.SUPER_ADMIN]} />}>
          <Route element={<DashboardLayout />}>
            <Route path="/admin/dashboard" element={<AdminDashboardPage />} />
            <Route path="/admin/users" element={<UserManagementPage />} />
            <Route path="/admin/roles" element={<RoleManagementPage />} />
            <Route path="/admin/events" element={<MyEventsPage isAdminView />} />
            <Route path="/admin/bookings" element={<BookingOverviewPage />} />
            <Route
              path="/admin/reports"
              element={<ReportsPage title="Platform Reports" subtitle="Global event and booking analytics" />}
            />
            <Route path="/admin/settings" element={<AdminSettingsPage />} />
          </Route>
        </Route>

        {/* Event Organiser Routes */}
        <Route element={<ProtectedRoute allowedRoles={[USER_ROLES.EVENT_ORGANISER]} />}>
          <Route element={<DashboardLayout />}>
            <Route path="/organiser/dashboard" element={<OrganiserDashboardPage />} />
            <Route path="/organiser/events" element={<MyEventsPage />} />
            <Route path="/organiser/events/create" element={<EventFormPage />} />
            <Route path="/organiser/events/:id/edit" element={<EventFormPage />} />
            <Route path="/organiser/participants" element={<EventParticipantsPage />} />
            <Route path="/organiser/bookings" element={<OrganiserBookingsPage />} />
            <Route path="/organiser/attendance" element={<AttendancePage />} />
            <Route
              path="/organiser/reports"
              element={<ReportsPage title="Organiser Reports" subtitle="Analytics for your managed events" />}
            />
          </Route>
        </Route>

        {/* Participant Routes */}
        <Route element={<ProtectedRoute allowedRoles={[USER_ROLES.PARTICIPANT]} />}>
          <Route element={<DashboardLayout />}>
            <Route path="/participant/dashboard" element={<ParticipantDashboardPage />} />
            <Route path="/participant/events" element={<EventsListPage detailBasePath="/participant/events" />} />
            <Route path="/participant/events/:id" element={<EventDetailsPage backPath="/participant/events" />} />
            <Route path="/participant/bookings" element={<MyBookingsPage />} />
            <Route path="/participant/history" element={<BookingHistoryPage />} />
            <Route path="/participant/notifications" element={<NotificationsPage />} />
            <Route path="/participant/profile" element={<ProfilePage />} />
          </Route>
        </Route>

        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </BrowserRouter>
  );
}
