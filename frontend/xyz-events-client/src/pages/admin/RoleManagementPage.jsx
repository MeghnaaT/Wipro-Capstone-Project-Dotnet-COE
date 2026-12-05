import { useEffect, useState } from 'react';
import { authService } from '../../services/authService';
import { useToast } from '../../hooks/useToast';
import { USER_ROLES } from '../../utils/constants';
import { extractErrorMessage } from '../../utils/formatters';
import LoadingSpinner from '../../components/LoadingSpinner';
import StatusBadge from '../../components/StatusBadge';
import ConfirmDialog from '../../components/ConfirmDialog';

export default function RoleManagementPage() {
  const { showSuccess, showError } = useToast();
  const [users, setUsers] = useState([]);
  const [loading, setLoading] = useState(true);
  const [pendingChange, setPendingChange] = useState(null);
  const [saving, setSaving] = useState(false);

  const loadUsers = async () => {
    setLoading(true);
    try {
      setUsers(await authService.getAllUsers());
    } catch (err) {
      showError(extractErrorMessage(err));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadUsers();
  }, []);

  const confirmAssign = async () => {
    if (!pendingChange) return;
    setSaving(true);
    try {
      await authService.assignRole(pendingChange.user.id, pendingChange.newRole);
      showSuccess(`Assigned "${pendingChange.newRole}" to ${pendingChange.user.email}.`);
      setPendingChange(null);
      await loadUsers();
    } catch (err) {
      showError(extractErrorMessage(err));
    } finally {
      setSaving(false);
    }
  };

  if (loading) return <LoadingSpinner message="Loading role assignments..." />;

  const roleList = [USER_ROLES.PARTICIPANT, USER_ROLES.EVENT_ORGANISER, USER_ROLES.SUPER_ADMIN];

  return (
    <div>
      <div className="page-header">
        <div>
          <h1 className="page-title">Role Management</h1>
          <p className="page-subtitle">Assign Super Admin, Event Organiser, or Participant roles</p>
        </div>
      </div>

      <div className="table-wrap">
        <table className="data-table">
          <thead>
            <tr>
              <th>User</th>
              <th>Email</th>
              <th>Current Role</th>
              <th>Assign Role</th>
            </tr>
          </thead>
          <tbody>
            {users.map((u) => (
              <tr key={u.id}>
                <td><strong>{u.firstName} {u.lastName}</strong></td>
                <td>{u.email}</td>
                <td><StatusBadge label={u.role} /></td>
                <td>
                  <select
                    className="form-control"
                    style={{ maxWidth: '210px' }}
                    value={u.role}
                    onChange={(e) => {
                      const newRole = e.target.value;
                      if (newRole !== u.role) {
                        setPendingChange({ user: u, newRole });
                      }
                    }}
                  >
                    {roleList.map((r) => (
                      <option key={r} value={r}>{r}</option>
                    ))}
                  </select>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <ConfirmDialog
        open={Boolean(pendingChange)}
        title="Confirm Role Change"
        message={`Change role for ${pendingChange?.user?.email} from "${pendingChange?.user?.role}" to "${pendingChange?.newRole}"?`}
        confirmText="Assign Role"
        variant="primary"
        loading={saving}
        onConfirm={confirmAssign}
        onCancel={() => setPendingChange(null)}
      />
    </div>
  );
}
