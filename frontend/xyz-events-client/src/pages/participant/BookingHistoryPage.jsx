import { useEffect, useState } from 'react';
import { bookingService } from '../../services/bookingService';
import { formatCurrency, formatDate, formatDateTime } from '../../utils/formatters';
import LoadingSpinner from '../../components/LoadingSpinner';
import StatusBadge from '../../components/StatusBadge';

export default function BookingHistoryPage() {
  const [bookings, setBookings] = useState([]);
  const [statusFilter, setStatusFilter] = useState('');
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    bookingService
      .getMyBookings()
      .then(setBookings)
      .catch(() => setBookings([]))
      .finally(() => setLoading(false));
  }, []);

  if (loading) return <LoadingSpinner message="Loading booking history..." />;

  const filtered = statusFilter
    ? bookings.filter((b) => b.bookingStatusName === statusFilter)
    : bookings;

  return (
    <div>
      <div className="page-header">
        <div>
          <h1 className="page-title">Booking History</h1>
          <p className="page-subtitle">Complete record of all your event registrations</p>
        </div>
        <select
          className="form-control"
          style={{ width: '200px' }}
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

      {filtered.length === 0 ? (
        <div className="card" style={{ textAlign: 'center', color: 'var(--color-text-muted)' }}>
          No booking records match your filter.
        </div>
      ) : (
        <div className="table-wrap">
          <table className="data-table">
            <thead>
              <tr>
                <th>Reference</th>
                <th>Event</th>
                <th>Event Date</th>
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
                  <td>{formatDate(b.eventDate)}</td>
                  <td>{formatDateTime(b.bookingDate)}</td>
                  <td>{formatCurrency(b.totalAmount)}</td>
                  <td><StatusBadge label={b.bookingStatusName} /></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
