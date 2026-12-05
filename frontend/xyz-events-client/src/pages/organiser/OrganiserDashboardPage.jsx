import { useEffect, useState } from 'react';
import { Calendar, CalendarPlus, CheckCircle2, Clock, Ticket, Users } from 'lucide-react';
import { Link } from 'react-router-dom';
import {
  Bar, BarChart, CartesianGrid, Cell, Legend, Pie, PieChart,
  ResponsiveContainer, Tooltip, XAxis, YAxis,
} from 'recharts';
import { reportService } from '../../services/reportService';
import LoadingSpinner from '../../components/LoadingSpinner';

const PIE_COLORS = ['#059669', '#dc2626', '#4338ca'];

export default function OrganiserDashboardPage() {
  const [data, setData] = useState(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    reportService
      .getOrganiserDashboard()
      .then(setData)
      .catch(() => setData(null))
      .finally(() => setLoading(false));
  }, []);

  if (loading) return <LoadingSpinner message="Loading organiser dashboard..." />;
  if (!data) return <div className="alert alert-danger">Unable to load organiser metrics.</div>;

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.5rem' }}>
      <div className="page-header" style={{ marginBottom: 0 }}>
        <div>
          <h1 className="page-title">Organiser Dashboard</h1>
          <p className="page-subtitle">Events created, seat availability, waitlists, and attendance statistics</p>
        </div>
        <Link to="/organiser/events/create" className="btn btn-primary">
          <CalendarPlus size={16} /> Create Event
        </Link>
      </div>

      <div className="grid grid-3">
        <div className="stat-card">
          <div><div className="stat-label">Total Events Created</div><div className="stat-value">{data.totalEventsCreated}</div></div>
          <div className="stat-icon"><Calendar size={20} /></div>
        </div>
        <div className="stat-card">
          <div><div className="stat-label">Upcoming Events</div><div className="stat-value">{data.upcomingEvents}</div></div>
          <div className="stat-icon" style={{ backgroundColor: 'var(--color-info-soft)', color: 'var(--color-info)' }}><Calendar size={20} /></div>
        </div>
        <div className="stat-card">
          <div><div className="stat-label">Published Events</div><div className="stat-value">{data.publishedEvents}</div></div>
          <div className="stat-icon" style={{ backgroundColor: 'var(--color-success-soft)', color: 'var(--color-success)' }}><CheckCircle2 size={20} /></div>
        </div>
        <div className="stat-card">
          <div><div className="stat-label">Total Registrations</div><div className="stat-value">{data.totalRegistrations}</div></div>
          <div className="stat-icon"><Ticket size={20} /></div>
        </div>
        <div className="stat-card">
          <div><div className="stat-label">Available Seats</div><div className="stat-value">{data.availableSeats}</div></div>
          <div className="stat-icon" style={{ backgroundColor: 'var(--color-secondary-soft)', color: 'var(--color-secondary)' }}><Users size={20} /></div>
        </div>
        <div className="stat-card">
          <div><div className="stat-label">Waitlisted Participants</div><div className="stat-value">{data.waitlistedParticipants}</div></div>
          <div className="stat-icon" style={{ backgroundColor: 'var(--color-warning-soft)', color: 'var(--color-warning)' }}><Clock size={20} /></div>
        </div>
      </div>

      <div className="grid grid-2">
        <div className="card">
          <h2 style={{ fontSize: '1.05rem', fontWeight: 600, marginBottom: '1rem' }}>Capacity &amp; Registrations per Event</h2>
          <div style={{ width: '100%', height: 280 }}>
            <ResponsiveContainer>
              <BarChart data={data.eventUtilization}>
                <CartesianGrid strokeDasharray="3 3" stroke="#e2e8f0" />
                <XAxis dataKey="title" tick={{ fontSize: 12 }} />
                <YAxis allowDecimals={false} />
                <Tooltip />
                <Legend />
                <Bar dataKey="confirmed" name="Confirmed/Attended" fill="#4338ca" radius={[4, 4, 0, 0]} />
                <Bar dataKey="waitlisted" name="Waitlisted" fill="#7c3aed" radius={[4, 4, 0, 0]} />
                <Bar dataKey="capacity" name="Capacity" fill="#cbd5e1" radius={[4, 4, 0, 0]} />
              </BarChart>
            </ResponsiveContainer>
          </div>
        </div>

        <div className="card">
          <h2 style={{ fontSize: '1.05rem', fontWeight: 600, marginBottom: '1rem' }}>
            Attendance Statistics (Attended: {data.attendedCount} · No-Show: {data.noShowCount})
          </h2>
          <div style={{ width: '100%', height: 280 }}>
            <ResponsiveContainer>
              <PieChart>
                <Pie data={data.attendanceStats.filter((x) => x.count > 0)} dataKey="count" nameKey="name" cx="50%" cy="50%" outerRadius={85} label>
                  {data.attendanceStats.filter((x) => x.count > 0).map((_, idx) => (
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
    </div>
  );
}
