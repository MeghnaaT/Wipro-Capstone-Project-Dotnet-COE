import { useEffect, useState } from 'react';
import { ArrowRight, CalendarCheck, ShieldCheck, Users } from 'lucide-react';
import { Link } from 'react-router-dom';
import { eventService } from '../../services/eventService';
import EventCard from '../../components/EventCard';
import LoadingSpinner from '../../components/LoadingSpinner';

export default function LandingPage() {
  const [featuredEvents, setFeaturedEvents] = useState([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    eventService
      .getPublishedEvents({ pageNumber: 1, pageSize: 3, sortBy: 'eventDate', sortOrder: 'asc' })
      .then((res) => setFeaturedEvents(res.items || []))
      .catch(() => setFeaturedEvents([]))
      .finally(() => setLoading(false));
  }, []);

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '2.5rem' }}>
      <section className="card" style={{ padding: '3rem 2rem', textAlign: 'center' }}>
        <span className="badge badge-secondary" style={{ marginBottom: '1rem' }}>
          XYZ Events Management Platform
        </span>
        <h1 style={{ fontSize: '2.25rem', fontWeight: 700, color: 'var(--color-text)', marginBottom: '0.85rem' }}>
          Discover, Organise &amp; Manage Events Seamlessly
        </h1>
        <p style={{ maxWidth: '640px', margin: '0 auto 1.75rem', color: 'var(--color-text-muted)', fontSize: '1.02rem' }}>
          A unified platform for participants, event organisers, and administrators — featuring real-time seat tracking, automated waitlists, and attendance management.
        </p>
        <div style={{ display: 'flex', justifyContent: 'center', gap: '0.85rem', flexWrap: 'wrap' }}>
          <Link to="/events" className="btn btn-primary">
            Browse Published Events <ArrowRight size={16} />
          </Link>
          <Link to="/register" className="btn btn-outline">
            Create Participant Account
          </Link>
        </div>
      </section>

      <section className="grid grid-3">
        <div className="card">
          <div className="stat-icon" style={{ marginBottom: '0.85rem' }}>
            <CalendarCheck size={22} />
          </div>
          <h3 style={{ fontSize: '1.05rem', fontWeight: 600, marginBottom: '0.4rem' }}>Real-Time Capacity</h3>
          <p style={{ fontSize: '0.88rem', color: 'var(--color-text-muted)' }}>
            Live seat availability with transactional booking protection and automatic FIFO waitlist promotion.
          </p>
        </div>
        <div className="card">
          <div className="stat-icon" style={{ marginBottom: '0.85rem', backgroundColor: 'var(--color-secondary-soft)', color: 'var(--color-secondary)' }}>
            <Users size={22} />
          </div>
          <h3 style={{ fontSize: '1.05rem', fontWeight: 600, marginBottom: '0.4rem' }}>Organiser Toolkit</h3>
          <p style={{ fontSize: '0.88rem', color: 'var(--color-text-muted)' }}>
            Create, edit, publish events, track registrations, and verify participant attendance from one dashboard.
          </p>
        </div>
        <div className="card">
          <div className="stat-icon" style={{ marginBottom: '0.85rem' }}>
            <ShieldCheck size={22} />
          </div>
          <h3 style={{ fontSize: '1.05rem', fontWeight: 600, marginBottom: '0.4rem' }}>Role-Based Security</h3>
          <p style={{ fontSize: '0.88rem', color: 'var(--color-text-muted)' }}>
            Secured with ASP.NET Core Identity &amp; JWT Bearer authentication across Super Admin, Organiser, and Participant roles.
          </p>
        </div>
      </section>

      <section>
        <div className="page-header">
          <div>
            <h2 className="page-title" style={{ fontSize: '1.35rem' }}>Upcoming Published Events</h2>
            <p className="page-subtitle">Explore live events open for registration</p>
          </div>
          <Link to="/events" className="btn btn-outline btn-sm">
            View All Events <ArrowRight size={14} />
          </Link>
        </div>

        {loading ? (
          <LoadingSpinner message="Loading upcoming events..." />
        ) : featuredEvents.length === 0 ? (
          <div className="card" style={{ textAlign: 'center', color: 'var(--color-text-muted)' }}>
            No published events are currently scheduled. Check back soon!
          </div>
        ) : (
          <div className="grid grid-3">
            {featuredEvents.map((ev) => (
              <EventCard key={ev.eventId} event={ev} />
            ))}
          </div>
        )}
      </section>
    </div>
  );
}
