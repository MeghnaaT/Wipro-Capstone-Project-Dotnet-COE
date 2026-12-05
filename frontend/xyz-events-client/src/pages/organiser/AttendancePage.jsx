import { useEffect, useState } from 'react';
import { CheckCircle, XCircle } from 'lucide-react';
import { eventService } from '../../services/eventService';
import { bookingService } from '../../services/bookingService';
import { useToast } from '../../hooks/useToast';
import { extractErrorMessage } from '../../utils/formatters';
import LoadingSpinner from '../../components/LoadingSpinner';
import StatusBadge from '../../components/StatusBadge';

export default function AttendancePage() {
  const { showSuccess, showError } = useToast();
  const [events, setEvents] = useState([]);
  const [selectedEventId, setSelectedEventId] = useState('');
  const [bookings, setBookings] = useState([]);
  const [loading, setLoading] = useState(true);

  const loadBookings = async (evId) => {
    if (!evId) return;
    const data = await bookingService.getEventParticipants(evId).catch(() => []);
    setBookings(data.filter((b) => ['Confirmed', 'Attended', 'NoShow'].includes(b.bookingStatusName)));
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

  const handleMark = async (bookingId, attended) => {
    try {
      await bookingService.markAttendance(bookingId, attended);
      showSuccess(attended ? 'Marked as Attended.' : 'Marked as No-Show.');
      await loadBookings(selectedEventId);
    } catch (err) {
      showError(extractErrorMessage(err));
    }
  };

  if (loading) return <LoadingSpinner message="Loading attendance sheet..." />;

  return (
    <div>
      <div className="page-header">
        <div>
          <h1 className="page-title">Attendance Check-In</h1>
          <p className="page-subtitle">Mark confirmed participants as Attended or No-Show</p>
        </div>
        <select
          className="form-control"
          style={{ maxWidth: '320px' }}
          value={selectedEventId}
          onChange={(e) => {
            setSelectedEventId(e.target.value);
            loadBookings(e.target.value);
          }}
        >
          {events.map((ev) => <option key={ev.eventId} value={ev.eventId}>{ev.title}</option>)}
        </select>
      </div>

      {bookings.length === 0 ? (
        <div className="card" style={{ textAlign: 'center', color: 'var(--color-text-muted)' }}>
          No confirmed participants to check in for this event.
        </div>
      ) : (
        <div className="table-wrap">
          <table className="data-table">
            <thead>
              <tr>
                <th>Reference</th>
                <th>Participant</th>
                <th>Email</th>
                <th>Status</th>
                <th>Mark Attendance</th>
              </tr>
            </thead>
            <tbody>
              {bookings.map((b) => (
                <tr key={b.bookingId}>
                  <td><code>{b.bookingReference}</code></td>
                  <td>{b.participantName}</td>
                  <td>{b.participantEmail}</td>
                  <td><StatusBadge label={b.bookingStatusName} /></td>
                  <td>
                    <div style={{ display: 'flex', gap: '0.5rem' }}>
                      <button
                        type="button"
                        className="btn btn-primary btn-sm"
                        disabled={b.bookingStatusName === 'Attended'}
                        onClick={() => handleMark(b.bookingId, true)}
                      >
                        <CheckCircle size={14} /> Attended
                      </button>
                      <button
                        type="button"
                        className="btn btn-outline btn-sm"
                        disabled={b.bookingStatusName === 'NoShow'}
                        onClick={() => handleMark(b.bookingId, false)}
                      >
                        <XCircle size={14} /> No-Show
                      </button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
