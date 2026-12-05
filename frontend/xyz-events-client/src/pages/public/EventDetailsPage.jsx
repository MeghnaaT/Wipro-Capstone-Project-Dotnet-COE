import { useEffect, useState } from 'react';
import { ArrowLeft, Calendar, Clock, MapPin, Ticket, Users } from 'lucide-react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { eventService } from '../../services/eventService';
import { bookingService } from '../../services/bookingService';
import { useAuth } from '../../hooks/useAuth';
import { useToast } from '../../hooks/useToast';
import { USER_ROLES } from '../../utils/constants';
import { extractErrorMessage, formatCurrency, formatDate, formatDateTime, formatTime } from '../../utils/formatters';
import LoadingSpinner from '../../components/LoadingSpinner';
import StatusBadge from '../../components/StatusBadge';
import ConfirmDialog from '../../components/ConfirmDialog';

export default function EventDetailsPage({ backPath = '/events' }) {
  const { id } = useParams();
  const navigate = useNavigate();
  const { isAuthenticated, role } = useAuth();
  const { showSuccess, showError } = useToast();

  const [event, setEvent] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [confirmOpen, setConfirmOpen] = useState(false);
  const [bookingLoading, setBookingLoading] = useState(false);

  const loadEvent = async () => {
    setLoading(true);
    setError('');
    try {
      const data = await eventService.getEventById(id);
      setEvent(data);
    } catch (err) {
      setError(extractErrorMessage(err, 'Failed to load event details.'));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadEvent();
  }, [id]);

  const handleBook = async () => {
    setBookingLoading(true);
    try {
      const booking = await bookingService.createBooking(event.eventId);
      showSuccess(
        booking.bookingStatusName === 'Confirmed'
          ? `Booking confirmed! Reference: ${booking.bookingReference}`
          : `Added to waitlist! Reference: ${booking.bookingReference}`
      );
      setConfirmOpen(false);
      await loadEvent();
    } catch (err) {
      showError(extractErrorMessage(err, 'Unable to complete booking.'));
    } finally {
      setBookingLoading(false);
    }
  };

  if (loading) return <LoadingSpinner message="Loading event details..." />;
  if (error) return <div className="alert alert-danger">{error}</div>;
  if (!event) return null;

  const isFull = event.availableCapacity <= 0;

  return (
    <div>
      <Link to={backPath} className="btn btn-outline btn-sm" style={{ marginBottom: '1.25rem' }}>
        <ArrowLeft size={15} /> Back to Events
      </Link>

      <div className="card">
        <div style={{ display: 'flex', justifyContent: 'space-between', flexWrap: 'wrap', gap: '1rem', marginBottom: '1rem' }}>
          <div>
            <div style={{ display: 'flex', gap: '0.5rem', marginBottom: '0.6rem' }}>
              <span className="badge badge-primary">{event.categoryName}</span>
              <StatusBadge label={event.eventStatusName} />
            </div>
            <h1 className="page-title">{event.title}</h1>
            <p className="page-subtitle">Organised by {event.organizerName}</p>
          </div>
          <div style={{ textAlign: 'right' }}>
            <div style={{ fontSize: '0.8rem', color: 'var(--color-text-muted)' }}>Ticket Price</div>
            <div style={{ fontSize: '1.5rem', fontWeight: 700, color: 'var(--color-primary)' }}>
              {formatCurrency(event.ticketPrice)}
            </div>
          </div>
        </div>

        <p style={{ marginBottom: '1.5rem', color: 'var(--color-text)', whiteSpace: 'pre-line' }}>
          {event.description}
        </p>

        <div className="grid grid-2" style={{ marginBottom: '1.5rem', padding: '1rem', background: 'var(--color-bg)', borderRadius: 'var(--radius-md)' }}>
          <div style={{ display: 'flex', alignItems: 'center', gap: '0.6rem' }}>
            <Calendar size={18} color="var(--color-primary)" />
            <div>
              <div className="stat-label">Event Date</div>
              <strong>{formatDate(event.eventDate)}</strong>
            </div>
          </div>
          <div style={{ display: 'flex', alignItems: 'center', gap: '0.6rem' }}>
            <Clock size={18} color="var(--color-primary)" />
            <div>
              <div className="stat-label">Time</div>
              <strong>{formatTime(event.startTime)} - {formatTime(event.endTime)}</strong>
            </div>
          </div>
          <div style={{ display: 'flex', alignItems: 'center', gap: '0.6rem' }}>
            <MapPin size={18} color="var(--color-primary)" />
            <div>
              <div className="stat-label">Location</div>
              <strong>{event.venueName ? `${event.venueName}, ` : ''}{event.location}</strong>
            </div>
          </div>
          <div style={{ display: 'flex', alignItems: 'center', gap: '0.6rem' }}>
            <Users size={18} color="var(--color-primary)" />
            <div>
              <div className="stat-label">Availability</div>
              <strong>{event.availableCapacity} / {event.totalCapacity} seats left</strong>
            </div>
          </div>
        </div>

        <div style={{ fontSize: '0.85rem', color: 'var(--color-text-muted)', marginBottom: '1.5rem' }}>
          Registration Window: {formatDateTime(event.registrationStartDate)} — {formatDateTime(event.registrationEndDate)}
        </div>

        {!isAuthenticated ? (
          <button type="button" className="btn btn-primary" onClick={() => navigate('/login')}>
            <Ticket size={16} /> Sign in as Participant to Book
          </button>
        ) : role === USER_ROLES.PARTICIPANT ? (
          <button
            type="button"
            className="btn btn-primary"
            disabled={event.eventStatusName !== 'Published'}
            onClick={() => setConfirmOpen(true)}
          >
            <Ticket size={16} />
            {isFull ? 'Join Waitlist' : 'Book Seat Now'}
          </button>
        ) : null}
      </div>

      <ConfirmDialog
        open={confirmOpen}
        title={isFull ? 'Join Event Waitlist' : 'Confirm Event Booking'}
        message={
          isFull
            ? `All seats for "${event.title}" are currently booked. Would you like to join the waitlist?`
            : `Confirm your booking for "${event.title}" (${formatCurrency(event.ticketPrice)})?`
        }
        confirmText={isFull ? 'Join Waitlist' : 'Confirm Booking'}
        variant="primary"
        loading={bookingLoading}
        onConfirm={handleBook}
        onCancel={() => setConfirmOpen(false)}
      />
    </div>
  );
}
