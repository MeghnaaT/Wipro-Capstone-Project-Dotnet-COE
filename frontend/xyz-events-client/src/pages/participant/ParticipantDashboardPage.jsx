import { useEffect, useState } from 'react';
import { Calendar, CheckCircle2, Clock, Ticket, XCircle } from 'lucide-react';
import { Link } from 'react-router-dom';
import { reportService } from '../../services/reportService';
import { useAuth } from '../../hooks/useAuth';
import { formatDate, formatDateTime } from '../../utils/formatters';
import LoadingSpinner from '../../components/LoadingSpinner';
import StatusBadge from '../../components/StatusBadge';

export default function ParticipantDashboardPage() {
  const { user } = useAuth();
  const [data, setData] = useState(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    reportService
      .getParticipantDashboard()
      .then(setData)
      .catch(() => setData(null))
      .finally(() => setLoading(false));
  }, []);

  if (loading) return <LoadingSpinner message="Loading participant dashboard..." />;

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.5rem' }}>
      <div className="page-header" style={{ marginBottom: 0 }}>
        <div>
          <h1 className="page-title">Welcome, {user?.firstName}</h1>
          <p className="page-subtitle">Your upcoming booked events and recent booking activity</p>
        </div>
        <Link to="/participant/events" className="btn btn-primary">
          <Calendar size={16} /> Browse Events
        </Link>
      </div>

      <div className="grid grid-4">
        <div className="stat-card">
          <div><div className="stat-label">Upcoming Booked Events</div><div className="stat-value">{data?.upcomingBookedEvents ?? 0}</div></div>
          <div className="stat-icon"><Calendar size={20} /></div>
        </div>
        <div className="stat-card">
          <div><div className="stat-label">Total Bookings</div><div className="stat-value">{data?.totalBookings ?? 0}</div></div>
          <div className="stat-icon"><Ticket size={20} /></div>
        </div>
        <div className="stat-card">
          <div><div className="stat-label">Confirmed Bookings</div><div className="stat-value">{data?.confirmedBookings ?? 0}</div></div>
          <div className="stat-icon" style={{ backgroundColor: 'var(--color-success-soft)', color: 'var(--color-success)' }}><CheckCircle2 size={20} /></div>
        </div>
        <div className="stat-card">
          <div><div className="stat-label">Waitlisted / Cancelled</div><div className="stat-value">{data?.waitlistedBookings ?? 0} / {data?.cancelledBookings ?? 0}</div></div>
          <div className="stat-icon" style={{ backgroundColor: 'var(--color-warning-soft)', color: 'var(--color-warning)' }}>
            {(data?.cancelledBookings ?? 0) > 0 ? <XCircle size={20} /> : <Clock size={20} />}
          </div>
        </div>
      </div>

      <div className="grid grid-2">
        <div className="card">
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '1rem' }}>
            <h2 style={{ fontSize: '1.05rem', fontWeight: 600 }}>Upcoming Booked Events</h2>
            <Link to="/participant/bookings" className="btn btn-outline btn-sm">Manage</Link>
          </div>
          {!data || data.upcomingEvents.length === 0 ? (
            <p style={{ color: 'var(--color-text-muted)' }}>No upcoming booked events.</p>
          ) : (
            <div className="table-wrap">
              <table className="data-table">
                <thead><tr><th>Event</th><th>Date</th><th>Status</th></tr></thead>
                <tbody>
                  {data.upcomingEvents.map((ev) => (
                    <tr key={ev.bookingId}>
                      <td><Link to={`/participant/events/${ev.eventId}`} style={{ color: 'var(--color-primary)', fontWeight: 500 }}>{ev.eventTitle}</Link></td>
                      <td>{formatDate(ev.eventDate)}</td>
                      <td><StatusBadge label={ev.status} /></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>

        <div className="card">
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '1rem' }}>
            <h2 style={{ fontSize: '1.05rem', fontWeight: 600 }}>Recent Activity</h2>
            <Link to="/participant/history" className="btn btn-outline btn-sm">Full History</Link>
          </div>
          {!data || data.recentActivity.length === 0 ? (
            <p style={{ color: 'var(--color-text-muted)' }}>No recent activity.</p>
          ) : (
            <div className="table-wrap">
              <table className="data-table">
                <thead><tr><th>Reference</th><th>Event</th><th>Status</th><th>Updated</th></tr></thead>
                <tbody>
                  {data.recentActivity.map((a) => (
                    <tr key={a.id}>
                      <td><code>{a.bookingReference}</code></td>
                      <td>{a.eventTitle}</td>
                      <td><StatusBadge label={a.status} /></td>
                      <td>{formatDateTime(a.timestamp)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
