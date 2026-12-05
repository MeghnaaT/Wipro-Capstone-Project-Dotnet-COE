import { useState } from 'react';
import { Save } from 'lucide-react';
import { useAuth } from '../../hooks/useAuth';
import { useToast } from '../../hooks/useToast';
import { authService } from '../../services/authService';
import { extractErrorMessage } from '../../utils/formatters';

export default function ProfilePage() {
  const { user, refreshProfile } = useAuth();
  const { showSuccess, showError } = useToast();

  const [form, setForm] = useState({
    firstName: user?.firstName || '',
    lastName: user?.lastName || '',
    phoneNumber: user?.phoneNumber || '',
    profileImageUrl: user?.profileImageUrl || '',
  });
  const [saving, setSaving] = useState(false);

  const handleSubmit = async (e) => {
    e.preventDefault();
    if (!form.firstName.trim() || !form.lastName.trim()) {
      showError('First and last name are required.');
      return;
    }
    setSaving(true);
    try {
      await authService.updateProfile({
        firstName: form.firstName.trim(),
        lastName: form.lastName.trim(),
        phoneNumber: form.phoneNumber.trim() || null,
        profileImageUrl: form.profileImageUrl.trim() || null,
      });
      await refreshProfile();
      showSuccess('Profile updated successfully.');
    } catch (err) {
      showError(extractErrorMessage(err, 'Failed to update profile.'));
    } finally {
      setSaving(false);
    }
  };

  return (
    <div style={{ maxWidth: '640px' }}>
      <div className="page-header">
        <div>
          <h1 className="page-title">My Profile</h1>
          <p className="page-subtitle">Update your personal contact details</p>
        </div>
      </div>

      <div className="card">
        <form onSubmit={handleSubmit}>
          <div className="form-group">
            <label className="form-label">Email Address</label>
            <input className="form-control" value={user?.email || ''} disabled />
          </div>

          <div className="grid grid-2" style={{ gap: '0.85rem' }}>
            <div className="form-group">
              <label className="form-label" htmlFor="p-first">First Name</label>
              <input
                id="p-first"
                className="form-control"
                value={form.firstName}
                onChange={(e) => setForm({ ...form, firstName: e.target.value })}
                required
              />
            </div>
            <div className="form-group">
              <label className="form-label" htmlFor="p-last">Last Name</label>
              <input
                id="p-last"
                className="form-control"
                value={form.lastName}
                onChange={(e) => setForm({ ...form, lastName: e.target.value })}
                required
              />
            </div>
          </div>

          <div className="form-group">
            <label className="form-label" htmlFor="p-phone">Phone Number</label>
            <input
              id="p-phone"
              className="form-control"
              value={form.phoneNumber}
              onChange={(e) => setForm({ ...form, phoneNumber: e.target.value })}
            />
          </div>

          <div className="form-group">
            <label className="form-label" htmlFor="p-img">Profile Image URL</label>
            <input
              id="p-img"
              type="url"
              className="form-control"
              value={form.profileImageUrl}
              onChange={(e) => setForm({ ...form, profileImageUrl: e.target.value })}
              placeholder="https://..."
            />
          </div>

          <button type="submit" className="btn btn-primary" disabled={saving}>
            <Save size={16} />
            {saving ? 'Saving...' : 'Save Changes'}
          </button>
        </form>
      </div>
    </div>
  );
}
