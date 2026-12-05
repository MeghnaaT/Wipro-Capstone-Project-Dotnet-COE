import { Calendar, LayoutDashboard, LogOut } from 'lucide-react';
import { Link, NavLink, useNavigate } from 'react-router-dom';
import { useAuth } from '../hooks/useAuth';
import { APP_NAME, USER_ROLES } from '../utils/constants';

export function getDashboardPath(role) {
  switch (role) {
    case USER_ROLES.SUPER_ADMIN:
      return '/admin/dashboard';
    case USER_ROLES.EVENT_ORGANISER:
      return '/organiser/dashboard';
    default:
      return '/participant/dashboard';
  }
}

export default function Navbar() {
  const { isAuthenticated, user, role, logout } = useAuth();
  const navigate = useNavigate();

  const handleLogout = async () => {
    await logout();
    navigate('/login');
  };

  return (
    <header className="navbar">
      <div className="container navbar-inner">
        <Link to="/" className="brand">
          <Calendar size={22} color="var(--color-primary)" />
          <span>{APP_NAME}</span>
        </Link>

        <nav className="nav-links">
          <NavLink to="/" end>Home</NavLink>
          <NavLink to="/events">Events</NavLink>
          {isAuthenticated && (
            <NavLink to={getDashboardPath(role)}>Dashboard</NavLink>
          )}
        </nav>

        <div className="nav-actions">
          {isAuthenticated ? (
            <>
              <Link to={getDashboardPath(role)} className="btn btn-outline btn-sm">
                <LayoutDashboard size={15} />
                {user?.firstName || 'Portal'}
              </Link>
              <button type="button" className="btn btn-outline btn-sm" onClick={handleLogout}>
                <LogOut size={15} />
                Logout
              </button>
            </>
          ) : (
            <>
              <Link to="/login" className="btn btn-outline btn-sm">Login</Link>
              <Link to="/register" className="btn btn-primary btn-sm">Register</Link>
            </>
          )}
        </div>
      </div>
    </header>
  );
}
