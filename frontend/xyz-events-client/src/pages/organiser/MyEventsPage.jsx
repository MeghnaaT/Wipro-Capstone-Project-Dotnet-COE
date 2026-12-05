import { useCallback, useEffect, useState } from 'react';
import { Bell, CalendarPlus, CheckCircle, Edit, Trash2, Users, XCircle } from 'lucide-react';
import { Link } from 'react-router-dom';
import { eventService } from '../../services/eventService';
import { notificationService } from '../../services/notificationService';
import { useToast } from '../../hooks/useToast';
import { extractErrorMessage, formatDate, formatTime } from '../../utils/formatters';
import LoadingSpinner from '../../components/LoadingSpinner';
import StatusBadge from '../../components/StatusBadge';
import Pagination from '../../components/Pagination';
import ConfirmDialog from '../../components/ConfirmDialog';

export default function MyEventsPage({ isAdminView = false }) {
  const { showSuccess, showError } = useToast();
  const [eventsData, setEventsData] = useState({ items: [], pageNumber: 1, totalPages: 0 });
  const [search, setSearch] = useState('');
  const [status, setStatus] = useState('');
  const [pageNumber, setPageNumber] = useState(1);
  const [loading, setLoading] = useState(true);
  const [dialog, setDialog] = useState({ open: false, action: null, event: null });
  const [processing, setProcessing] = useState(false);

  const loadEvents = useCallback(async () => {
    setLoading(true);
    try {
      const params = { pageNumber, pageSize: 8, sortBy: 'createdAt', sortOrder: 'desc' };
      if (search.trim()) params.search = search.trim();
      if (status) params.status = status;
      const data = await eventService.getManagedEvents(params);
      setEventsData(data);
    } catch (err) {
      showError(extractErrorMessage(err, 'Failed to load events.'));
    } finally {
      setLoading(false);
    }
  }, [pageNumber, search, status, showError]);

  useEffect(() => {
    loadEvents();
  }, [loadEvents]);

  const executeAction = async () => {
    const { action, event } = dialog;
    if (!event) return;
    setProcessing(true);
    try {
      if (action === 'publish') {
        await eventService.publishEvent(event.eventId);
        showSuccess(`"${event.title}" published.`);
      } else if (action === 'cancel') {
        await eventService.cancelEvent(event.eventId);
        showSuccess(`"${event.title}" cancelled.`);
      } else if (action === 'delete') {
        await eventService.deleteEvent(event.eventId);
        showSuccess(`"${event.title}" deleted.`);
      }
      setDialog({ open: false, action: null, event: null });
      await loadEvents();
    } catch (err) {
      showError(extractErrorMessage(err, 'Action failed.'));
    } finally {
      setProcessing(false);
    }
  };

  return (
    <div>
      <div className="page-header">
        <div>
          <h1 className="page-title">{isAdminView ? 'Event Overview' : 'My Events'}</h1>
          <p className="page-subtitle">
            {isAdminView ? 'View and manage all platform events' : 'Create, edit, publish, and manage your events'}
          </p>
        </div>
        {!isAdminView && (
          <Link to="/organiser/events/create" className="btn btn-primary">
            <CalendarPlus size={16} /> Create Event
          </Link>
        )}
      </div>

      <div className="card" style={{ marginBottom: '1.25rem', display: 'flex', gap: '1rem', flexWrap: 'wrap' }}>
        <input
          className="form-control"
          style={{ maxWidth: '280px' }}
          placeholder="Search by title..."
          value={search}
          onChange={(e) => { setSearch(e.target.value); setPageNumber(1); }}
        />
        <select
          className="form-control"
          style={{ maxWidth: '180px' }}
          value={status}
          onChange={(e) => { setStatus(e.target.value); setPageNumber(1); }}
        >
          <option value="">All Statuses</option>
          <option value="1">Draft</option>
          <option value="2">Published</option>
          <option value="3">Cancelled</option>
          <option value="4">Completed</option>
        </select>
      </div>

      {loading ? (
        <LoadingSpinner message="Loading events..." />
      ) : eventsData.items.length === 0 ? (
        <div className="card" style={{ textAlign: 'center', color: 'var(--color-text-muted)' }}>
          No events found.
        </div>
      ) : (
        <>
          <div className="table-wrap">
            <table className="data-table">
              <thead>
                <tr>
                  <th>Title</th>
                  <th>Category</th>
                  <th>Date &amp; Time</th>
                  <th>Capacity</th>
                  <th>Status</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                {eventsData.items.map((ev) => (
                  <tr key={ev.eventId}>
                    <td><strong>{ev.title}</strong></td>
                    <td>{ev.categoryName}</td>
                    <td>{formatDate(ev.eventDate)} · {formatTime(ev.startTime)}</td>
                    <td>{ev.bookedSeats} / {ev.totalCapacity}</td>
                    <td><StatusBadge label={ev.eventStatusName} /></td>
                    <td>
                      <div style={{ display: 'flex', gap: '0.4rem', flexWrap: 'wrap' }}>
                        {!isAdminView && ev.eventStatusName !== 'Cancelled' && ev.eventStatusName !== 'Completed' && (
                          <Link to={`/organiser/events/${ev.eventId}/edit`} className="btn btn-outline btn-sm" title="Edit">
                            <Edit size={14} />
                          </Link>
                        )}
                        {ev.eventStatusName === 'Draft' && (
                          <button
                            type="button"
                            className="btn btn-primary btn-sm"
                            onClick={() => setDialog({ open: true, action: 'publish', event: ev })}
                            title="Publish"
                          >
                            <CheckCircle size={14} /> Publish
                          </button>
                        )}
                        {ev.eventStatusName !== 'Cancelled' && ev.eventStatusName !== 'Completed' && (
                          <button
                            type="button"
                            className="btn btn-outline btn-sm"
                            onClick={() => setDialog({ open: true, action: 'cancel', event: ev })}
                            title="Cancel Event"
                          >
                            <XCircle size={14} />
                          </button>
                        )}
                        {!isAdminView && (
                          <Link to={`/organiser/participants?eventId=${ev.eventId}`} className="btn btn-outline btn-sm" title="Participants">
                            <Users size={14} />
                          </Link>
                        )}
                        {ev.eventStatusName === 'Published' && (
                          <button
                            type="button"
                            className="btn btn-outline btn-sm"
                            title="Send Event Reminders"
                            onClick={async () => {
                              try {
                                const res = await notificationService.sendEventReminders(ev.eventId);
                                showSuccess(`Sent ${res.sentCount} reminder(s).`);
                              } catch (err) {
                                showError(extractErrorMessage(err));
                              }
                            }}
                          >
                            <Bell size={14} />
                          </button>
                        )}
                        <button
                          type="button"
                          className="btn btn-danger btn-sm"
                          onClick={() => setDialog({ open: true, action: 'delete', event: ev })}
                          title="Delete"
                        >
                          <Trash2 size={14} />
                        </button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pagination pageNumber={eventsData.pageNumber} totalPages={eventsData.totalPages} onPageChange={setPageNumber} />
        </>
      )}

      <ConfirmDialog
        open={dialog.open}
        title={
          dialog.action === 'publish'
            ? 'Publish Event'
            : dialog.action === 'cancel'
              ? 'Cancel Event'
              : 'Delete Event'
        }
        message={`Are you sure you want to ${dialog.action} "${dialog.event?.title}"?`}
        confirmText={dialog.action === 'publish' ? 'Publish' : dialog.action === 'cancel' ? 'Cancel Event' : 'Delete'}
        variant={dialog.action === 'publish' ? 'primary' : 'danger'}
        loading={processing}
        onConfirm={executeAction}
        onCancel={() => setDialog({ open: false, action: null, event: null })}
      />
    </div>
  );
}
