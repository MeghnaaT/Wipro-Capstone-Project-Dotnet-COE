import {
  BarChart3,
  Bell,
  Calendar,
  CalendarPlus,
  CheckSquare,
  ClipboardList,
  History,
  LayoutDashboard,
  LogOut,
  Settings,
  Shield,
  Ticket,
  User,
  Users,
} from 'lucide-react';
import { Link, NavLink, Outlet, useNavigate } from 'react-router-dom';
import { useAuth } from '../hooks/useAuth';
import { APP_NAME, USER_ROLES } from '../utils/constants';
import StatusBadge from '../components/StatusBadge';

const NAV_ITEMS = {
  [USER_ROLES.SUPER_ADMIN]: [
    { to: '/admin/dashboard', label: 'Dashboard', icon: LayoutDashboard },
    { to: '/admin/users', label: 'User Management', icon: Users },
    { to: '/admin/roles', label: 'Role Management', icon: Shield },
    { to: '/admin/events', label: 'Event Overview', icon: Calendar },
    { to: '/admin/bookings', label: 'Booking Overview', icon: Ticket },
    { to: '/admin/reports', label: 'Reports', icon: BarChart3 },
    { to: '/admin/settings', label: 'Settings', icon: Settings },
  ],
  [USER_ROLES.EVENT_ORGANISER]: [
    { to: '/organiser/dashboard', label: 'Dashboard', icon: LayoutDashboard },
    { to: '/organiser/events', label: 'My Events', icon: Calendar },
    { to: '/organiser/events/create', label: 'Create Event', icon: CalendarPlus },
    { to: '/organiser/participants', label: 'Event Participants', icon: Users },
    { to: '/organiser/bookings', label: 'Booking Management', icon: ClipboardList },
    { to: '/organiser/attendance', label: 'Attendance', icon: CheckSquare },
    { to: '/organiser/reports', label: 'Reports', icon: BarChart3 },
  ],
  [USER_ROLES.PARTICIPANT]: [
    { to: '/participant/dashboard', label: 'Dashboard', icon: LayoutDashboard },
    { to: '/participant/events', label: 'Browse Events', icon: Calendar },
    { to: '/participant/bookings', label: 'My Bookings', icon: Ticket },
    { to: '/participant/history', label: 'Booking History', icon: History },
    { to: '/participant/notifications', label: 'Notifications', icon: Bell },
    { to: '/participant/profile', label: 'Profile', icon: User },
  ],
};

export default function DashboardLayout() {
  const { user, role, logout } = useAuth();
  const navigate = useNavigate();
  const items = NAV_ITEMS[role] || [];

  const handleLogout = async () => {
    await logout();
    navigate('/login');
  };

  return (
    <div className="dashboard-shell">
      <aside className="sidebar">
        <Link to="/" className="sidebar-brand">
          <Calendar size={20} color="var(--color-primary)" />
          <span>{APP_NAME.replace(' Management System', '')}</span>
        </Link>

        <nav className="sidebar-nav">
          {items.map((item) => {
            const Icon = item.icon;
            return (
              <NavLink
                key={item.to}
                to={item.to}
                className={({ isActive }) => `sidebar-link${isActive ? ' active' : ''}`}
              >
                <Icon size={18} />
                <span>{item.label}</span>
              </NavLink>
            );
          })}
        </nav>

        <button
          type="button"
          className="btn btn-outline"
          style={{ width: '100%', justifyContent: 'flex-start', marginTop: '1rem' }}
          onClick={handleLogout}
        >
          <LogOut size={16} />
          <span>Logout</span>
        </button>
      </aside>

      <div className="dashboard-main">
        <header className="dashboard-topbar">
          <div style={{ display: 'flex', alignItems: 'center', gap: '0.75rem' }}>
            <Link to="/events" className="btn btn-outline btn-sm">Public Events</Link>
            {role === USER_ROLES.PARTICIPANT && (
              <Link to="/participant/notifications" className="btn btn-outline btn-sm" title="Notification Centre">
                <Bell size={15} /> Notifications
              </Link>
            )}
          </div>
          <div style={{ display: 'flex', alignItems: 'center', gap: '0.75rem' }}>
            <span style={{ fontSize: '0.9rem', fontWeight: 500 }}>
              {user?.firstName} {user?.lastName}
            </span>
            <StatusBadge label={role} />
          </div>
        </header>

        <main className="dashboard-content">
          <Outlet />
        </main>
      </div>
    </div>
  );
}
