import { useEffect, useState } from 'react';
import { Bell, CheckCheck } from 'lucide-react';
import { notificationService } from '../../services/notificationService';
import { useToast } from '../../hooks/useToast';
import { extractErrorMessage, formatDateTime } from '../../utils/formatters';
import LoadingSpinner from '../../components/LoadingSpinner';

export default function NotificationsPage() {
  const { showSuccess, showError } = useToast();
  const [items, setItems] = useState([]);
  const [typeFilter, setTypeFilter] = useState('');
  const [unreadOnly, setUnreadOnly] = useState(false);
  const [loading, setLoading] = useState(true);

  const loadNotifications = async () => {
    setLoading(true);
    try {
      const data = await notificationService.getMyNotifications();
      setItems(data);
    } catch (err) {
      showError(extractErrorMessage(err, 'Failed to load notifications.'));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadNotifications();
  }, []);

  const handleMarkRead = async (id) => {
    try {
      await notificationService.markAsRead(id);
      setItems((prev) => prev.map((n) => (n.notificationId === id ? { ...n, isRead: true } : n)));
    } catch (err) {
      showError(extractErrorMessage(err));
    }
  };

  const handleMarkAllRead = async () => {
    try {
      await notificationService.markAllAsRead();
      setItems((prev) => prev.map((n) => ({ ...n, isRead: true })));
      showSuccess('All notifications marked as read.');
    } catch (err) {
      showError(extractErrorMessage(err));
    }
  };

  if (loading) return <LoadingSpinner message="Loading notifications..." />;

  const filtered = items.filter((n) => {
    if (unreadOnly && n.isRead) return false;
    if (typeFilter && n.type !== typeFilter) return false;
    return true;
  });

  return (
    <div>
      <div className="page-header">
        <div>
          <h1 className="page-title">In-App Notification Centre</h1>
          <p className="page-subtitle">Booking confirmations, waitlist updates, event cancellations, and reminders</p>
        </div>
        <div style={{ display: 'flex', gap: '0.65rem', flexWrap: 'wrap', alignItems: 'center' }}>
          <select
            className="form-control"
            style={{ width: '190px' }}
            value={typeFilter}
            onChange={(e) => setTypeFilter(e.target.value)}
          >
            <option value="">All Types</option>
            <option value="BookingConfirmation">Booking Confirmation</option>
            <option value="BookingCancellation">Cancellation Alert</option>
            <option value="EventUpdate">Event Update / Cancel</option>
            <option value="EventReminder">Event Reminder</option>
            <option value="SystemAlert">Waitlist / System</option>
          </select>
          <label style={{ display: 'flex', alignItems: 'center', gap: '0.35rem', fontSize: '0.88rem' }}>
            <input type="checkbox" checked={unreadOnly} onChange={(e) => setUnreadOnly(e.target.checked)} />
            Unread only
          </label>
          {items.some((n) => !n.isRead) && (
            <button type="button" className="btn btn-outline btn-sm" onClick={handleMarkAllRead}>
              <CheckCheck size={15} /> Mark All Read
            </button>
          )}
        </div>
      </div>

      {filtered.length === 0 ? (
        <div className="card" style={{ textAlign: 'center', color: 'var(--color-text-muted)' }}>
          No notifications match your current filter.
        </div>
      ) : (
        <div style={{ display: 'flex', flexDirection: 'column', gap: '0.75rem' }}>
          {filtered.map((n) => (
            <div
              key={n.notificationId}
              className="card"
              style={{
                borderLeft: n.isRead ? '1px solid var(--color-border)' : '4px solid var(--color-primary)',
                display: 'flex',
                justifyContent: 'space-between',
                alignItems: 'center',
                gap: '1rem',
              }}
            >
              <div style={{ display: 'flex', gap: '0.85rem', alignItems: 'flex-start' }}>
                <Bell size={18} color={n.isRead ? 'var(--color-text-muted)' : 'var(--color-primary)'} style={{ marginTop: '3px' }} />
                <div>
                  <div style={{ display: 'flex', gap: '0.5rem', alignItems: 'center' }}>
                    <strong>{n.title}</strong>
                    {!n.isRead && <span className="badge badge-primary">Unread</span>}
                  </div>
                  <p style={{ fontSize: '0.9rem', color: 'var(--color-text-muted)', margin: '0.2rem 0' }}>{n.message}</p>
                  <span style={{ fontSize: '0.78rem', color: 'var(--color-text-muted)' }}>{formatDateTime(n.createdAt)}</span>
                </div>
              </div>
              {!n.isRead && (
                <button type="button" className="btn btn-outline btn-sm" onClick={() => handleMarkRead(n.notificationId)}>
                  Mark Read
                </button>
              )}
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
