import { useEffect, useState } from 'react';
import { XCircle } from 'lucide-react';
import { Link } from 'react-router-dom';
import { bookingService } from '../../services/bookingService';
import { useToast } from '../../hooks/useToast';
import { extractErrorMessage, formatCurrency, formatDate, formatTime } from '../../utils/formatters';
import LoadingSpinner from '../../components/LoadingSpinner';
import StatusBadge from '../../components/StatusBadge';
import ConfirmDialog from '../../components/ConfirmDialog';

export default function MyBookingsPage() {
  const { showSuccess, showError } = useToast();
  const [bookings, setBookings] = useState([]);
  const [loading, setLoading] = useState(true);
  const [cancelTarget, setCancelTarget] = useState(null);
  const [cancelling, setCancelling] = useState(false);

  const loadBookings = async () => {
    setLoading(true);
    try {
      const data = await bookingService.getMyBookings();
      setBookings(data.filter((b) => b.bookingStatusName === 'Confirmed' || b.bookingStatusName === 'Waitlisted'));
    } catch (err) {
      showError(extractErrorMessage(err, 'Failed to load bookings.'));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadBookings();
  }, []);

  const handleCancel = async () => {
    if (!cancelTarget) return;
    setCancelling(true);
    try {
      await bookingService.cancelBooking(cancelTarget.bookingId);
      showSuccess(`Booking ${cancelTarget.bookingReference} cancelled.`);
      setCancelTarget(null);
      await loadBookings();
    } catch (err) {
      showError(extractErrorMessage(err, 'Failed to cancel booking.'));
    } finally {
      setCancelling(false);
    }
  };

  if (loading) return <LoadingSpinner message="Loading active bookings..." />;

  return (
    <div>
      <div className="page-header">
        <div>
          <h1 className="page-title">My Active Bookings</h1>
          <p className="page-subtitle">Manage your confirmed and waitlisted event registrations</p>
        </div>
        <Link to="/participant/events" className="btn btn-primary">Browse Events</Link>
      </div>

      {bookings.length === 0 ? (
        <div className="card" style={{ textAlign: 'center', color: 'var(--color-text-muted)' }}>
          No active bookings found.
        </div>
      ) : (
        <div className="table-wrap">
          <table className="data-table">
            <thead>
              <tr>
                <th>Reference</th>
                <th>Event</th>
                <th>Date &amp; Time</th>
                <th>Location</th>
                <th>Amount</th>
                <th>Status</th>
                <th>Action</th>
              </tr>
            </thead>
            <tbody>
              {bookings.map((b) => (
                <tr key={b.bookingId}>
                  <td><code>{b.bookingReference}</code></td>
                  <td>
                    <Link to={`/participant/events/${b.eventId}`} style={{ color: 'var(--color-primary)', fontWeight: 500 }}>
                      {b.eventTitle}
                    </Link>
                  </td>
                  <td>{formatDate(b.eventDate)} · {formatTime(b.startTime)}</td>
                  <td>{b.location}</td>
                  <td>{formatCurrency(b.totalAmount)}</td>
                  <td><StatusBadge label={b.bookingStatusName} /></td>
                  <td>
                    <button
                      type="button"
                      className="btn btn-danger btn-sm"
                      onClick={() => setCancelTarget(b)}
                    >
                      <XCircle size={14} /> Cancel
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <ConfirmDialog
        open={Boolean(cancelTarget)}
        title="Cancel Booking"
        message={`Are you sure you want to cancel booking ${cancelTarget?.bookingReference} for "${cancelTarget?.eventTitle}"?`}
        confirmText="Yes, Cancel Booking"
        loading={cancelling}
        onConfirm={handleCancel}
        onCancel={() => setCancelTarget(null)}
      />
    </div>
  );
}
