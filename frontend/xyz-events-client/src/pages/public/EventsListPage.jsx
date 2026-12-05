import { useCallback, useEffect, useState } from 'react';
import { Search } from 'lucide-react';
import { categoryService } from '../../services/categoryService';
import { eventService } from '../../services/eventService';
import EventCard from '../../components/EventCard';
import LoadingSpinner from '../../components/LoadingSpinner';
import Pagination from '../../components/Pagination';

export default function EventsListPage({ detailBasePath = '/events' }) {
  const [categories, setCategories] = useState([]);
  const [eventsData, setEventsData] = useState({ items: [], totalCount: 0, pageNumber: 1, totalPages: 0 });
  const [loading, setLoading] = useState(true);

  const [filters, setFilters] = useState({
    search: '',
    categoryId: '',
    eventDate: '',
    sortBy: 'eventDate',
    sortOrder: 'asc',
    pageNumber: 1,
    pageSize: 6,
  });

  useEffect(() => {
    categoryService.getCategories().then(setCategories).catch(() => setCategories([]));
  }, []);

  const fetchEvents = useCallback(async () => {
    setLoading(true);
    try {
      const params = {
        pageNumber: filters.pageNumber,
        pageSize: filters.pageSize,
        sortBy: filters.sortBy,
        sortOrder: filters.sortOrder,
      };
      if (filters.search.trim()) params.search = filters.search.trim();
      if (filters.categoryId) params.categoryId = filters.categoryId;
      if (filters.eventDate) params.eventDate = filters.eventDate;

      const data = await eventService.getPublishedEvents(params);
      setEventsData(data);
    } catch {
      setEventsData({ items: [], totalCount: 0, pageNumber: 1, totalPages: 0 });
    } finally {
      setLoading(false);
    }
  }, [filters]);

  useEffect(() => {
    fetchEvents();
  }, [fetchEvents]);

  return (
    <div>
      <div className="page-header">
        <div>
          <h1 className="page-title">Published Events</h1>
          <p className="page-subtitle">Browse, search, and filter upcoming events</p>
        </div>
      </div>

      <div className="card" style={{ marginBottom: '1.5rem' }}>
        <div className="grid grid-4" style={{ gap: '0.85rem' }}>
          <div>
            <label className="form-label" htmlFor="ev-search">Search Name</label>
            <div style={{ position: 'relative' }}>
              <Search size={15} style={{ position: 'absolute', left: '10px', top: '11px', color: 'var(--color-text-muted)' }} />
              <input
                id="ev-search"
                className="form-control"
                style={{ paddingLeft: '2rem' }}
                placeholder="Search events..."
                value={filters.search}
                onChange={(e) => setFilters({ ...filters, search: e.target.value, pageNumber: 1 })}
              />
            </div>
          </div>

          <div>
            <label className="form-label" htmlFor="ev-cat">Category</label>
            <select
              id="ev-cat"
              className="form-control"
              value={filters.categoryId}
              onChange={(e) => setFilters({ ...filters, categoryId: e.target.value, pageNumber: 1 })}
            >
              <option value="">All Categories</option>
              {categories.map((c) => (
                <option key={c.categoryId} value={c.categoryId}>{c.name}</option>
              ))}
            </select>
          </div>

          <div>
            <label className="form-label" htmlFor="ev-date">Event Date</label>
            <input
              id="ev-date"
              type="date"
              className="form-control"
              value={filters.eventDate}
              onChange={(e) => setFilters({ ...filters, eventDate: e.target.value, pageNumber: 1 })}
            />
          </div>

          <div>
            <label className="form-label" htmlFor="ev-sort">Sort By</label>
            <select
              id="ev-sort"
              className="form-control"
              value={`${filters.sortBy}:${filters.sortOrder}`}
              onChange={(e) => {
                const [sortBy, sortOrder] = e.target.value.split(':');
                setFilters({ ...filters, sortBy, sortOrder, pageNumber: 1 });
              }}
            >
              <option value="eventDate:asc">Date (Soonest First)</option>
              <option value="eventDate:desc">Date (Latest First)</option>
              <option value="title:asc">Title (A-Z)</option>
              <option value="title:desc">Title (Z-A)</option>
            </select>
          </div>
        </div>
      </div>

      {loading ? (
        <LoadingSpinner message="Loading events..." />
      ) : eventsData.items.length === 0 ? (
        <div className="card" style={{ textAlign: 'center', color: 'var(--color-text-muted)' }}>
          No published events match your current filters.
        </div>
      ) : (
        <>
          <div className="grid grid-3">
            {eventsData.items.map((ev) => (
              <EventCard key={ev.eventId} event={ev} detailBasePath={detailBasePath} />
            ))}
          </div>
          <Pagination
            pageNumber={eventsData.pageNumber}
            totalPages={eventsData.totalPages}
            onPageChange={(p) => setFilters({ ...filters, pageNumber: p })}
          />
        </>
      )}
    </div>
  );
}
