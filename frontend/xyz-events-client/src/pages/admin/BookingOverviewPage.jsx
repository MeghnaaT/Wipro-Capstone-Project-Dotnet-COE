import { useEffect, useState } from 'react';
import { bookingService } from '../../services/bookingService';
import { formatCurrency, formatDateTime } from '../../utils/formatters';
import LoadingSpinner from '../../components/LoadingSpinner';
import StatusBadge from '../../components/StatusBadge';

export default function BookingOverviewPage() {
  const [bookings, setBookings] = useState([]);
  const [statusFilter, setStatusFilter] = useState('');
  const [search, setSearch] = useState('');
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    bookingService
      .getAllBookings()
      .then(setBookings)
      .catch(() => setBookings([]))
      .finally(() => setLoading(false));
  }, []);

  if (loading) return <LoadingSpinner message="Loading all bookings..." />;

  const filtered = bookings.filter((b) => {
    if (statusFilter && b.bookingStatusName !== statusFilter) return false;
    const q = search.trim().toLowerCase();
    if (!q) return true;
    return (
      b.bookingReference.toLowerCase().includes(q) ||
      b.eventTitle.toLowerCase().includes(q) ||
      b.participantEmail.toLowerCase().includes(q)
    );
  });

  return (
    <div>
      <div className="page-header">
        <div>
          <h1 className="page-title">Booking Overview</h1>
          <p className="page-subtitle">All bookings across every event on the platform</p>
        </div>
        <div style={{ display: 'flex', gap: '0.75rem' }}>
          <input
            className="form-control"
            style={{ width: '240px' }}
            placeholder="Search ref, event, email..."
            value={search}
            onChange={(e) => setSearch(e.target.value)}
          />
          <select
            className="form-control"
            style={{ width: '170px' }}
            value={statusFilter}
            onChange={(e) => setStatusFilter(e.target.value)}
          >
            <option value="">All Statuses</option>
            <option value="Confirmed">Confirmed</option>
            <option value="Waitlisted">Waitlisted</option>
            <option value="Attended">Attended</option>
            <option value="NoShow">NoShow</option>
            <option value="Cancelled">Cancelled</option>
          </select>
        </div>
      </div>

      <div className="table-wrap">
        <table className="data-table">
          <thead>
            <tr>
              <th>Reference</th>
              <th>Event</th>
              <th>Participant</th>
              <th>Booked On</th>
              <th>Amount</th>
              <th>Status</th>
            </tr>
          </thead>
          <tbody>
            {filtered.map((b) => (
              <tr key={b.bookingId}>
                <td><code>{b.bookingReference}</code></td>
                <td>{b.eventTitle}</td>
                <td>{b.participantName} ({b.participantEmail})</td>
                <td>{formatDateTime(b.bookingDate)}</td>
                <td>{formatCurrency(b.totalAmount)}</td>
                <td><StatusBadge label={b.bookingStatusName} /></td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}
