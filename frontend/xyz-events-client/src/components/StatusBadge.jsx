const STATUS_CLASSES = {
  Published: 'badge-success',
  Confirmed: 'badge-success',
  Attended: 'badge-primary',
  Active: 'badge-success',
  Draft: 'badge-muted',
  Waitlisted: 'badge-warning',
  Cancelled: 'badge-danger',
  Inactive: 'badge-danger',
  NoShow: 'badge-danger',
  Completed: 'badge-info',
  'Super Admin': 'badge-secondary',
  'Event Organiser': 'badge-primary',
  Participant: 'badge-info',
};

export default function StatusBadge({ label }) {
  const cls = STATUS_CLASSES[label] || 'badge-muted';
  return <span className={`badge ${cls}`}>{label}</span>;
}
