import { useCallback, useEffect, useState } from 'react';
import { Download } from 'lucide-react';
import { Bar, BarChart, CartesianGrid, Cell, Legend, Pie, PieChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import { reportService } from '../../services/reportService';
import { eventService } from '../../services/eventService';
import { useToast } from '../../hooks/useToast';
import { extractErrorMessage, formatCurrency, formatDate, formatDateTime } from '../../utils/formatters';
import LoadingSpinner from '../../components/LoadingSpinner';
import StatusBadge from '../../components/StatusBadge';

const PIE_COLORS = ['#4338ca', '#d97706', '#dc2626', '#059669', '#64748b'];

export default function ReportsPage({ title = 'Analytics & Reports', subtitle = 'Event-wise participant, booking, and attendance reports' }) {
  const { showSuccess, showError } = useToast();
  const [summary, setSummary] = useState(null);
  const [events, setEvents] = useState([]);
  const [rows, setRows] = useState([]);
  const [loading, setLoading] = useState(true);
  const [exporting, setExporting] = useState(false);

  const [filters, setFilters] = useState({
    reportType: 'participants',
    eventId: '',
    fromDate: '',
    toDate: '',
  });

  useEffect(() => {
    Promise.all([
      reportService.getSummary().catch(() => null),
      eventService.getManagedEvents({ pageNumber: 1, pageSize: 100 }).catch(() => ({ items: [] })),
    ]).then(([sum, evRes]) => {
      setSummary(sum);
      setEvents(evRes.items || []);
    });
  }, []);

  const loadDetailed = useCallback(async () => {
    setLoading(true);
    try {
      const params = { reportType: filters.reportType };
      if (filters.eventId) params.eventId = filters.eventId;
      if (filters.fromDate) params.fromDate = filters.fromDate;
      if (filters.toDate) params.toDate = filters.toDate;
      const data = await reportService.getDetailedReport(params);
      setRows(data);
    } catch (err) {
      showError(extractErrorMessage(err, 'Failed to load report.'));
      setRows([]);
    } finally {
      setLoading(false);
    }
  }, [filters, showError]);

  useEffect(() => {
    loadDetailed();
  }, [loadDetailed]);

  const handleExportCsv = async () => {
    setExporting(true);
    try {
      const params = { reportType: filters.reportType };
      if (filters.eventId) params.eventId = filters.eventId;
      if (filters.fromDate) params.fromDate = filters.fromDate;
      if (filters.toDate) params.toDate = filters.toDate;
      await reportService.exportCsv(params);
      showSuccess('CSV report downloaded.');
    } catch (err) {
      showError(extractErrorMessage(err, 'CSV export failed.'));
    } finally {
      setExporting(false);
    }
  };

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.5rem' }}>
      <div className="page-header" style={{ marginBottom: 0 }}>
        <div>
          <h1 className="page-title">{title}</h1>
          <p className="page-subtitle">{subtitle}</p>
        </div>
        <button type="button" className="btn btn-primary" onClick={handleExportCsv} disabled={exporting}>
          <Download size={16} /> {exporting ? 'Exporting...' : 'Export CSV'}
        </button>
      </div>

      {summary && (
        <div className="grid grid-2">
          <div className="card">
            <h2 style={{ fontSize: '1.05rem', fontWeight: 600, marginBottom: '1rem' }}>Event Capacity Utilization</h2>
            <div style={{ width: '100%', height: 260 }}>
              <ResponsiveContainer>
                <BarChart data={summary.eventUtilization}>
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
            <h2 style={{ fontSize: '1.05rem', fontWeight: 600, marginBottom: '1rem' }}>Bookings by Status</h2>
            <div style={{ width: '100%', height: 260 }}>
              <ResponsiveContainer>
                <PieChart>
                  <Pie data={summary.bookingsByStatus.filter((x) => x.count > 0)} dataKey="count" nameKey="name" cx="50%" cy="50%" outerRadius={85} label>
                    {summary.bookingsByStatus.filter((x) => x.count > 0).map((_, idx) => (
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
      )}

      <div className="card">
        <div className="grid grid-4" style={{ gap: '0.85rem', marginBottom: '1.25rem' }}>
          <div>
            <label className="form-label" htmlFor="rep-type">Report Type</label>
            <select
              id="rep-type"
              className="form-control"
              value={filters.reportType}
              onChange={(e) => setFilters({ ...filters, reportType: e.target.value })}
            >
              <option value="participants">Event-Wise Participants</option>
              <option value="bookings">Booking Report</option>
              <option value="attendance">Attendance Report</option>
            </select>
          </div>
          <div>
            <label className="form-label" htmlFor="rep-ev">Event Filter</label>
            <select
              id="rep-ev"
              className="form-control"
              value={filters.eventId}
              onChange={(e) => setFilters({ ...filters, eventId: e.target.value })}
            >
              <option value="">All Events</option>
              {events.map((ev) => <option key={ev.eventId} value={ev.eventId}>{ev.title}</option>)}
            </select>
          </div>
          <div>
            <label className="form-label" htmlFor="rep-from">From Date</label>
            <input
              id="rep-from"
              type="date"
              className="form-control"
              value={filters.fromDate}
              onChange={(e) => setFilters({ ...filters, fromDate: e.target.value })}
            />
          </div>
          <div>
            <label className="form-label" htmlFor="rep-to">To Date</label>
            <input
              id="rep-to"
              type="date"
              className="form-control"
              value={filters.toDate}
              onChange={(e) => setFilters({ ...filters, toDate: e.target.value })}
            />
          </div>
        </div>

        {loading ? (
          <LoadingSpinner message="Loading report rows..." />
        ) : rows.length === 0 ? (
          <p style={{ color: 'var(--color-text-muted)', textAlign: 'center', padding: '1.5rem 0' }}>
            No records match the selected filters.
          </p>
        ) : filters.reportType === 'bookings' ? (
          <div className="table-wrap">
            <table className="data-table">
              <thead>
                <tr><th>Reference</th><th>Event</th><th>Participant</th><th>Status</th><th>Booked On</th><th>Amount</th></tr>
              </thead>
              <tbody>
                {rows.map((r, i) => (
                  <tr key={i}>
                    <td><code>{r.bookingReference}</code></td>
                    <td>{r.eventTitle}</td>
                    <td>{r.participantName} ({r.participantEmail})</td>
                    <td><StatusBadge label={r.status} /></td>
                    <td>{formatDateTime(r.bookingDate)}</td>
                    <td>{formatCurrency(r.totalAmount)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        ) : filters.reportType === 'attendance' ? (
          <div className="table-wrap">
            <table className="data-table">
              <thead>
                <tr><th>Reference</th><th>Event</th><th>Participant</th><th>Status</th><th>Checked In At</th></tr>
              </thead>
              <tbody>
                {rows.map((r, i) => (
                  <tr key={i}>
                    <td><code>{r.bookingReference}</code></td>
                    <td>{r.eventTitle}</td>
                    <td>{r.participantName} ({r.participantEmail})</td>
                    <td><StatusBadge label={r.status} /></td>
                    <td>{r.checkedInAt ? formatDateTime(r.checkedInAt) : '—'}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        ) : (
          <div className="table-wrap">
            <table className="data-table">
              <thead>
                <tr><th>Event</th><th>Date</th><th>Status</th><th>Capacity</th><th>Confirmed</th><th>Waitlisted</th><th>Attended</th><th>Available</th></tr>
              </thead>
              <tbody>
                {rows.map((r) => (
                  <tr key={r.eventId}>
                    <td><strong>{r.eventTitle}</strong></td>
                    <td>{formatDate(r.eventDate)}</td>
                    <td><StatusBadge label={r.eventStatus} /></td>
                    <td>{r.totalCapacity}</td>
                    <td>{r.confirmed}</td>
                    <td>{r.waitlisted}</td>
                    <td>{r.attended}</td>
                    <td>{r.availableSeats}</td>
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
