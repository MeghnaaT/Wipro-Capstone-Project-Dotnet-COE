import { useEffect, useState } from 'react';
import { XCircle } from 'lucide-react';
import { eventService } from '../../services/eventService';
import { bookingService } from '../../services/bookingService';
import { useToast } from '../../hooks/useToast';
import { extractErrorMessage, formatDateTime } from '../../utils/formatters';
import LoadingSpinner from '../../components/LoadingSpinner';
import StatusBadge from '../../components/StatusBadge';
import ConfirmDialog from '../../components/ConfirmDialog';

export default function OrganiserBookingsPage() {
  const { showSuccess, showError } = useToast();
  const [events, setEvents] = useState([]);
  const [selectedEventId, setSelectedEventId] = useState('');
  const [bookings, setBookings] = useState([]);
  const [loading, setLoading] = useState(true);
  const [cancelTarget, setCancelTarget] = useState(null);
  const [processing, setProcessing] = useState(false);

  const loadBookings = async (evId) => {
    if (!evId) return;
    const data = await bookingService.getEventParticipants(evId).catch(() => []);
    setBookings(data);
  };

  useEffect(() => {
    eventService
      .getManagedEvents({ pageNumber: 1, pageSize: 100 })
      .then((res) => {
        const items = res.items || [];
        setEvents(items);
        if (items.length > 0) {
          setSelectedEventId(items[0].eventId);
          return loadBookings(items[0].eventId);
        }
      })
      .finally(() => setLoading(false));
  }, []);

  const handleSelectEvent = async (evId) => {
    setSelectedEventId(evId);
    await loadBookings(evId);
  };

  const handleCancel = async () => {
    if (!cancelTarget) return;
    setProcessing(true);
    try {
      await bookingService.cancelBooking(cancelTarget.bookingId);
      showSuccess('Booking cancelled (waitlist promoted if applicable).');
      setCancelTarget(null);
      await loadBookings(selectedEventId);
    } catch (err) {
      showError(extractErrorMessage(err));
    } finally {
      setProcessing(false);
    }
  };

  if (loading) return <LoadingSpinner message="Loading bookings..." />;

  return (
    <div>
      <div className="page-header">
        <div>
          <h1 className="page-title">Booking Management</h1>
          <p className="page-subtitle">Review confirmed and waitlisted bookings for your events</p>
        </div>
        <select
          className="form-control"
          style={{ maxWidth: '320px' }}
          value={selectedEventId}
          onChange={(e) => handleSelectEvent(e.target.value)}
        >
          {events.map((ev) => <option key={ev.eventId} value={ev.eventId}>{ev.title}</option>)}
        </select>
      </div>

      {bookings.length === 0 ? (
        <div className="card" style={{ textAlign: 'center', color: 'var(--color-text-muted)' }}>
          No bookings for the selected event.
        </div>
      ) : (
        <div className="table-wrap">
          <table className="data-table">
            <thead>
              <tr>
                <th>Reference</th>
                <th>Participant</th>
                <th>Booked Date</th>
                <th>Status</th>
                <th>Action</th>
              </tr>
            </thead>
            <tbody>
              {bookings.map((b) => (
                <tr key={b.bookingId}>
                  <td><code>{b.bookingReference}</code></td>
                  <td>{b.participantName} ({b.participantEmail})</td>
                  <td>{formatDateTime(b.bookingDate)}</td>
                  <td><StatusBadge label={b.bookingStatusName} /></td>
                  <td>
                    {(b.bookingStatusName === 'Confirmed' || b.bookingStatusName === 'Waitlisted') && (
                      <button type="button" className="btn btn-danger btn-sm" onClick={() => setCancelTarget(b)}>
                        <XCircle size={14} /> Cancel
                      </button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <ConfirmDialog
        open={Boolean(cancelTarget)}
        title="Cancel Participant Booking"
        message={`Cancel booking ${cancelTarget?.bookingReference} for ${cancelTarget?.participantName}?`}
        confirmText="Cancel Booking"
        loading={processing}
        onConfirm={handleCancel}
        onCancel={() => setCancelTarget(null)}
      />
    </div>
  );
}
