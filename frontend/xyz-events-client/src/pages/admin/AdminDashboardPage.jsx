import { useEffect, useState } from 'react';
import { Calendar, CheckCircle2, Clock, Ticket, Users, XCircle } from 'lucide-react';
import {
  Bar, BarChart, CartesianGrid, Cell, Legend, Line, LineChart,
  Pie, PieChart, ResponsiveContainer, Tooltip, XAxis, YAxis,
} from 'recharts';
import { reportService } from '../../services/reportService';
import { formatDateTime } from '../../utils/formatters';
import LoadingSpinner from '../../components/LoadingSpinner';

const PIE_COLORS = ['#4338ca', '#d97706', '#dc2626', '#059669', '#64748b'];

export default function AdminDashboardPage() {
  const [data, setData] = useState(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    reportService
      .getAdminDashboard()
      .then(setData)
      .catch(() => setData(null))
      .finally(() => setLoading(false));
  }, []);

  if (loading) return <LoadingSpinner message="Loading Super Admin dashboard..." />;
  if (!data) return <div className="alert alert-danger">Unable to load dashboard metrics.</div>;

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.5rem' }}>
      <div className="page-header" style={{ marginBottom: 0 }}>
        <div>
          <h1 className="page-title">Super Admin Dashboard</h1>
          <p className="page-subtitle">Platform-wide users, events, bookings, and activity</p>
        </div>
      </div>

      <div className="grid grid-3">
        <div className="stat-card">
          <div><div className="stat-label">Total Users</div><div className="stat-value">{data.totalUsers}</div></div>
          <div className="stat-icon"><Users size={20} /></div>
        </div>
        <div className="stat-card">
          <div><div className="stat-label">Total Participants</div><div className="stat-value">{data.totalParticipants}</div></div>
          <div className="stat-icon" style={{ backgroundColor: 'var(--color-info-soft)', color: 'var(--color-info)' }}><Users size={20} /></div>
        </div>
        <div className="stat-card">
          <div><div className="stat-label">Total Organisers</div><div className="stat-value">{data.totalOrganisers}</div></div>
          <div className="stat-icon" style={{ backgroundColor: 'var(--color-secondary-soft)', color: 'var(--color-secondary)' }}><Users size={20} /></div>
        </div>
        <div className="stat-card">
          <div><div className="stat-label">Total Events</div><div className="stat-value">{data.totalEvents}</div></div>
          <div className="stat-icon"><Calendar size={20} /></div>
        </div>
        <div className="stat-card">
          <div><div className="stat-label">Published Events</div><div className="stat-value">{data.publishedEvents}</div></div>
          <div className="stat-icon" style={{ backgroundColor: 'var(--color-success-soft)', color: 'var(--color-success)' }}><CheckCircle2 size={20} /></div>
        </div>
        <div className="stat-card">
          <div><div className="stat-label">Cancelled Events</div><div className="stat-value">{data.cancelledEvents}</div></div>
          <div className="stat-icon" style={{ backgroundColor: 'var(--color-danger-soft)', color: 'var(--color-danger)' }}><XCircle size={20} /></div>
        </div>
        <div className="stat-card">
          <div><div className="stat-label">Total Bookings</div><div className="stat-value">{data.totalBookings}</div></div>
          <div className="stat-icon"><Ticket size={20} /></div>
        </div>
        <div className="stat-card">
          <div><div className="stat-label">Confirmed Bookings</div><div className="stat-value">{data.confirmedBookings}</div></div>
          <div className="stat-icon" style={{ backgroundColor: 'var(--color-success-soft)', color: 'var(--color-success)' }}><CheckCircle2 size={20} /></div>
        </div>
        <div className="stat-card">
          <div><div className="stat-label">Waitlisted Bookings</div><div className="stat-value">{data.waitlistedBookings}</div></div>
          <div className="stat-icon" style={{ backgroundColor: 'var(--color-warning-soft)', color: 'var(--color-warning)' }}><Clock size={20} /></div>
        </div>
      </div>

      <div className="grid grid-2">
        <div className="card">
          <h2 style={{ fontSize: '1.05rem', fontWeight: 600, marginBottom: '1rem' }}>Events by Category</h2>
          <div style={{ width: '100%', height: 270 }}>
            <ResponsiveContainer>
              <BarChart data={data.eventsByCategory}>
                <CartesianGrid strokeDasharray="3 3" stroke="#e2e8f0" />
                <XAxis dataKey="name" tick={{ fontSize: 12 }} />
                <YAxis allowDecimals={false} />
                <Tooltip />
                <Bar dataKey="count" name="Events" fill="#4338ca" radius={[4, 4, 0, 0]} />
              </BarChart>
            </ResponsiveContainer>
          </div>
        </div>

        <div className="card">
          <h2 style={{ fontSize: '1.05rem', fontWeight: 600, marginBottom: '1rem' }}>Monthly Event Trends</h2>
          <div style={{ width: '100%', height: 270 }}>
            <ResponsiveContainer>
              <LineChart data={data.monthlyEventTrends}>
                <CartesianGrid strokeDasharray="3 3" stroke="#e2e8f0" />
                <XAxis dataKey="month" tick={{ fontSize: 12 }} />
                <YAxis allowDecimals={false} />
                <Tooltip />
                <Line type="monotone" dataKey="count" name="Events" stroke="#7c3aed" strokeWidth={2.5} />
              </LineChart>
            </ResponsiveContainer>
          </div>
        </div>

        <div className="card">
          <h2 style={{ fontSize: '1.05rem', fontWeight: 600, marginBottom: '1rem' }}>Booking Trends</h2>
          <div style={{ width: '100%', height: 270 }}>
            <ResponsiveContainer>
              <BarChart data={data.bookingTrends}>
                <CartesianGrid strokeDasharray="3 3" stroke="#e2e8f0" />
                <XAxis dataKey="month" tick={{ fontSize: 12 }} />
                <YAxis allowDecimals={false} />
                <Tooltip />
                <Legend />
                <Bar dataKey="confirmed" name="Confirmed" fill="#4338ca" radius={[4, 4, 0, 0]} />
                <Bar dataKey="waitlisted" name="Waitlisted" fill="#d97706" radius={[4, 4, 0, 0]} />
                <Bar dataKey="cancelled" name="Cancelled" fill="#dc2626" radius={[4, 4, 0, 0]} />
              </BarChart>
            </ResponsiveContainer>
          </div>
        </div>

        <div className="card">
          <h2 style={{ fontSize: '1.05rem', fontWeight: 600, marginBottom: '1rem' }}>Booking Status Distribution</h2>
          <div style={{ width: '100%', height: 270 }}>
            <ResponsiveContainer>
              <PieChart>
                <Pie data={data.bookingStatusDistribution.filter((x) => x.count > 0)} dataKey="count" nameKey="name" cx="50%" cy="50%" outerRadius={85} label>
                  {data.bookingStatusDistribution.filter((x) => x.count > 0).map((_, idx) => (
                    <Cell key={idx} fill={PIE_COLORS[idx % PIE_COLORS.length]} />
                  ))}
                </Pie>
                <Tooltip />
                <Legend />
              </PieChart>
            </ResponsiveContainer>
          </div>
        </div>
      </div>

      <div className="card">
        <h2 style={{ fontSize: '1.05rem', fontWeight: 600, marginBottom: '1rem' }}>Recent Activities</h2>
        {data.recentActivities.length === 0 ? (
          <p style={{ color: 'var(--color-text-muted)' }}>No recent activity recorded yet.</p>
        ) : (
          <div className="table-wrap">
            <table className="data-table">
              <thead>
                <tr><th>Type</th><th>Activity</th><th>Reference</th><th>Timestamp</th></tr>
              </thead>
              <tbody>
                {data.recentActivities.map((a) => (
                  <tr key={a.id}>
                    <td><span className="badge badge-primary">{a.type}</span></td>
                    <td>{a.description}</td>
                    <td><code>{a.reference}</code></td>
                    <td>{formatDateTime(a.timestamp)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
}
