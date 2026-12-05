import { useEffect, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { eventService } from '../../services/eventService';
import { bookingService } from '../../services/bookingService';
import { formatDateTime } from '../../utils/formatters';
import LoadingSpinner from '../../components/LoadingSpinner';
import StatusBadge from '../../components/StatusBadge';

export default function EventParticipantsPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const [events, setEvents] = useState([]);
  const [selectedEventId, setSelectedEventId] = useState(searchParams.get('eventId') || '');
  const [participants, setParticipants] = useState([]);
  const [search, setSearch] = useState('');
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    eventService
      .getManagedEvents({ pageNumber: 1, pageSize: 100 })
      .then((res) => {
        const items = res.items || [];
        setEvents(items);
        if (!selectedEventId && items.length > 0) {
          setSelectedEventId(items[0].eventId);
        }
      })
      .finally(() => setLoading(false));
  }, []);

  useEffect(() => {
    if (!selectedEventId) return;
    bookingService.getEventParticipants(selectedEventId).then(setParticipants).catch(() => setParticipants([]));
  }, [selectedEventId]);

  if (loading) return <LoadingSpinner message="Loading events..." />;

  const filtered = participants.filter((p) => {
    const q = search.trim().toLowerCase();
    if (!q) return true;
    return (
      p.participantName.toLowerCase().includes(q) ||
      p.participantEmail.toLowerCase().includes(q) ||
      p.bookingReference.toLowerCase().includes(q)
    );
  });

  return (
    <div>
      <div className="page-header">
        <div>
          <h1 className="page-title">Event Participants</h1>
          <p className="page-subtitle">View registered participants for your events</p>
        </div>
      </div>

      <div className="card" style={{ marginBottom: '1.25rem', display: 'flex', gap: '1rem', flexWrap: 'wrap' }}>
        <select
          className="form-control"
          style={{ maxWidth: '320px' }}
          value={selectedEventId}
          onChange={(e) => {
            setSelectedEventId(e.target.value);
            setSearchParams({ eventId: e.target.value });
          }}
        >
          {events.map((ev) => <option key={ev.eventId} value={ev.eventId}>{ev.title}</option>)}
        </select>
        <input
          className="form-control"
          style={{ maxWidth: '280px' }}
          placeholder="Search participant or reference..."
          value={search}
          onChange={(e) => setSearch(e.target.value)}
        />
      </div>

      {filtered.length === 0 ? (
        <div className="card" style={{ textAlign: 'center', color: 'var(--color-text-muted)' }}>
          No participants registered for this event yet.
        </div>
      ) : (
        <div className="table-wrap">
          <table className="data-table">
            <thead>
              <tr>
                <th>Reference</th>
                <th>Participant</th>
                <th>Email</th>
                <th>Booked At</th>
                <th>Status</th>
              </tr>
            </thead>
            <tbody>
              {filtered.map((p) => (
                <tr key={p.bookingId}>
                  <td><code>{p.bookingReference}</code></td>
                  <td>{p.participantName}</td>
                  <td>{p.participantEmail}</td>
                  <td>{formatDateTime(p.bookingDate)}</td>
                  <td><StatusBadge label={p.bookingStatusName} /></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
