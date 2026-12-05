import { Calendar, MapPin, Users } from 'lucide-react';
import { Link } from 'react-router-dom';
import { formatCurrency, formatDate, formatTime } from '../utils/formatters';
import StatusBadge from './StatusBadge';

export default function EventCard({ event, detailBasePath = '/events' }) {
  return (
    <article className="card" style={{ display: 'flex', flexDirection: 'column', justifyContent: 'space-between', gap: '1rem' }}>
      <div>
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '0.5rem', marginBottom: '0.75rem' }}>
          <span className="badge badge-primary">{event.categoryName || 'General'}</span>
          <StatusBadge label={event.eventStatusName} />
        </div>

        <h3 style={{ fontSize: '1.1rem', fontWeight: 600, marginBottom: '0.45rem' }}>
          {event.title}
        </h3>

        <p style={{ color: 'var(--color-text-muted)', fontSize: '0.88rem', marginBottom: '1rem', display: '-webkit-box', WebkitLineClamp: 2, WebkitBoxOrient: 'vertical', overflow: 'hidden' }}>
          {event.description}
        </p>

        <div style={{ display: 'flex', flexDirection: 'column', gap: '0.4rem', fontSize: '0.84rem', color: 'var(--color-text-muted)' }}>
          <div style={{ display: 'flex', alignItems: 'center', gap: '0.45rem' }}>
            <Calendar size={15} color="var(--color-primary)" />
            <span>{formatDate(event.eventDate)} · {formatTime(event.startTime)} - {formatTime(event.endTime)}</span>
          </div>
          <div style={{ display: 'flex', alignItems: 'center', gap: '0.45rem' }}>
            <MapPin size={15} color="var(--color-primary)" />
            <span>{event.venueName ? `${event.venueName}, ` : ''}{event.location}</span>
          </div>
          <div style={{ display: 'flex', alignItems: 'center', gap: '0.45rem' }}>
            <Users size={15} color="var(--color-primary)" />
            <span>{event.availableCapacity} / {event.totalCapacity} seats available</span>
          </div>
        </div>
      </div>

      <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', paddingTop: '0.75rem', borderTop: '1px solid var(--color-border)' }}>
        <strong style={{ fontSize: '0.98rem', color: 'var(--color-primary)' }}>
          {formatCurrency(event.ticketPrice)}
        </strong>
        <Link to={`${detailBasePath}/${event.eventId}`} className="btn btn-primary btn-sm">
          View Details
        </Link>
      </div>
    </article>
  );
}
