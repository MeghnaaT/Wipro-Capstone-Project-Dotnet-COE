import { useEffect, useState } from 'react';
import { ArrowLeft, Save } from 'lucide-react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { categoryService } from '../../services/categoryService';
import { eventService } from '../../services/eventService';
import { useToast } from '../../hooks/useToast';
import { extractErrorMessage } from '../../utils/formatters';
import LoadingSpinner from '../../components/LoadingSpinner';

export default function EventFormPage() {
  const { id } = useParams();
  const isEdit = Boolean(id);
  const navigate = useNavigate();
  const { showSuccess, showError } = useToast();

  const [categories, setCategories] = useState([]);
  const [loading, setLoading] = useState(isEdit);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');

  const [form, setForm] = useState({
    title: '',
    description: '',
    categoryId: '',
    location: '',
    venueName: '',
    bannerImageUrl: '',
    eventDate: '',
    startTime: '09:00',
    endTime: '17:00',
    registrationStartDate: '',
    registrationEndDate: '',
    ticketPrice: '0',
    totalCapacity: '50',
  });

  useEffect(() => {
    categoryService.getCategories().then((cats) => {
      setCategories(cats);
      if (!isEdit && cats.length > 0) {
        setForm((prev) => ({ ...prev, categoryId: prev.categoryId || cats[0].categoryId }));
      }
    });

    if (isEdit) {
      eventService
        .getEventById(id)
        .then((ev) => {
          setForm({
            title: ev.title,
            description: ev.description,
            categoryId: ev.categoryId,
            location: ev.location,
            venueName: ev.venueName || '',
            bannerImageUrl: ev.bannerImageUrl || '',
            eventDate: ev.eventDate.slice(0, 10),
            startTime: ev.startTime.slice(0, 5),
            endTime: ev.endTime.slice(0, 5),
            registrationStartDate: ev.registrationStartDate.slice(0, 16),
            registrationEndDate: ev.registrationEndDate.slice(0, 16),
            ticketPrice: String(ev.ticketPrice),
            totalCapacity: String(ev.totalCapacity),
          });
        })
        .catch((err) => setError(extractErrorMessage(err, 'Failed to load event.')))
        .finally(() => setLoading(false));
    }
  }, [id, isEdit]);

  const handleSubmit = async (e) => {
    e.preventDefault();
    setError('');

    if (!form.title.trim()) {
      setError('Event title is mandatory.');
      return;
    }
    if (Number(form.totalCapacity) <= 0) {
      setError('Total capacity must be positive.');
      return;
    }
    if (form.endTime <= form.startTime) {
      setError('End time must be after start time.');
      return;
    }

    const payload = {
      title: form.title.trim(),
      description: form.description.trim(),
      categoryId: form.categoryId,
      location: form.location.trim(),
      venueName: form.venueName.trim(),
      bannerImageUrl: form.bannerImageUrl.trim() || null,
      eventDate: form.eventDate,
      startTime: `${form.startTime}:00`,
      endTime: `${form.endTime}:00`,
      registrationStartDate: new Date(form.registrationStartDate).toISOString(),
      registrationEndDate: new Date(form.registrationEndDate).toISOString(),
      ticketPrice: Number(form.ticketPrice),
      totalCapacity: Number(form.totalCapacity),
    };

    setSaving(true);
    try {
      if (isEdit) {
        await eventService.updateEvent(id, payload);
        showSuccess('Event updated successfully.');
      } else {
        await eventService.createEvent(payload);
        showSuccess('Event created as Draft.');
      }
      navigate('/organiser/events');
    } catch (err) {
      const msg = extractErrorMessage(err, 'Failed to save event.');
      setError(msg);
      showError(msg);
    } finally {
      setSaving(false);
    }
  };

  if (loading) return <LoadingSpinner message="Loading event..." />;

  return (
    <div style={{ maxWidth: '820px' }}>
      <Link to="/organiser/events" className="btn btn-outline btn-sm" style={{ marginBottom: '1rem' }}>
        <ArrowLeft size={15} /> Back to My Events
      </Link>

      <div className="page-header">
        <div>
          <h1 className="page-title">{isEdit ? 'Edit Event' : 'Create New Event'}</h1>
          <p className="page-subtitle">Configure schedule, capacity, and registration window</p>
        </div>
      </div>

      <div className="card">
        {error && <div className="alert alert-danger">{error}</div>}

        <form onSubmit={handleSubmit}>
          <div className="form-group">
            <label className="form-label" htmlFor="ev-title">Event Title</label>
            <input id="ev-title" className="form-control" value={form.title} onChange={(e) => setForm({ ...form, title: e.target.value })} required />
          </div>

          <div className="form-group">
            <label className="form-label" htmlFor="ev-desc">Description</label>
            <textarea id="ev-desc" rows={4} className="form-control" value={form.description} onChange={(e) => setForm({ ...form, description: e.target.value })} required />
          </div>

          <div className="grid grid-3" style={{ gap: '0.85rem' }}>
            <div className="form-group">
              <label className="form-label" htmlFor="ev-cat-sel">Category</label>
              <select id="ev-cat-sel" className="form-control" value={form.categoryId} onChange={(e) => setForm({ ...form, categoryId: e.target.value })} required>
                {categories.map((c) => <option key={c.categoryId} value={c.categoryId}>{c.name}</option>)}
              </select>
            </div>
            <div className="form-group">
              <label className="form-label" htmlFor="ev-loc">Location / City</label>
              <input id="ev-loc" className="form-control" value={form.location} onChange={(e) => setForm({ ...form, location: e.target.value })} required />
            </div>
            <div className="form-group">
              <label className="form-label" htmlFor="ev-venue">Venue Name</label>
              <input id="ev-venue" className="form-control" value={form.venueName} onChange={(e) => setForm({ ...form, venueName: e.target.value })} />
            </div>
          </div>

          <div className="grid grid-3" style={{ gap: '0.85rem' }}>
            <div className="form-group">
              <label className="form-label" htmlFor="ev-dt">Event Date</label>
              <input id="ev-dt" type="date" className="form-control" value={form.eventDate} onChange={(e) => setForm({ ...form, eventDate: e.target.value })} required />
            </div>
            <div className="form-group">
              <label className="form-label" htmlFor="ev-st">Start Time</label>
              <input id="ev-st" type="time" className="form-control" value={form.startTime} onChange={(e) => setForm({ ...form, startTime: e.target.value })} required />
            </div>
            <div className="form-group">
              <label className="form-label" htmlFor="ev-et">End Time</label>
              <input id="ev-et" type="time" className="form-control" value={form.endTime} onChange={(e) => setForm({ ...form, endTime: e.target.value })} required />
            </div>
          </div>

          <div className="grid grid-2" style={{ gap: '0.85rem' }}>
            <div className="form-group">
              <label className="form-label" htmlFor="ev-rs">Registration Starts</label>
              <input id="ev-rs" type="datetime-local" className="form-control" value={form.registrationStartDate} onChange={(e) => setForm({ ...form, registrationStartDate: e.target.value })} required />
            </div>
            <div className="form-group">
              <label className="form-label" htmlFor="ev-re">Registration Ends</label>
              <input id="ev-re" type="datetime-local" className="form-control" value={form.registrationEndDate} onChange={(e) => setForm({ ...form, registrationEndDate: e.target.value })} required />
            </div>
          </div>

          <div className="grid grid-2" style={{ gap: '0.85rem' }}>
            <div className="form-group">
              <label className="form-label" htmlFor="ev-cap">Total Capacity</label>
              <input id="ev-cap" type="number" min="1" className="form-control" value={form.totalCapacity} onChange={(e) => setForm({ ...form, totalCapacity: e.target.value })} required />
            </div>
            <div className="form-group">
              <label className="form-label" htmlFor="ev-price">Ticket Price (INR)</label>
              <input id="ev-price" type="number" min="0" step="0.01" className="form-control" value={form.ticketPrice} onChange={(e) => setForm({ ...form, ticketPrice: e.target.value })} required />
            </div>
          </div>

          <button type="submit" className="btn btn-primary" disabled={saving}>
            <Save size={16} />
            {saving ? 'Saving...' : isEdit ? 'Save Changes' : 'Create Draft Event'}
          </button>
        </form>
      </div>
    </div>
  );
}
