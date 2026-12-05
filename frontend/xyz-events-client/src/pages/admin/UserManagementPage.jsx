import { useEffect, useState } from 'react';
import { authService } from '../../services/authService';
import { useToast } from '../../hooks/useToast';
import { extractErrorMessage, formatDate } from '../../utils/formatters';
import LoadingSpinner from '../../components/LoadingSpinner';
import StatusBadge from '../../components/StatusBadge';

export default function UserManagementPage() {
  const { showSuccess, showError } = useToast();
  const [users, setUsers] = useState([]);
  const [search, setSearch] = useState('');
  const [loading, setLoading] = useState(true);

  const loadUsers = async () => {
    setLoading(true);
    try {
      const data = await authService.getAllUsers();
      setUsers(data);
    } catch (err) {
      showError(extractErrorMessage(err, 'Failed to load users.'));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadUsers();
  }, []);

  const toggleStatus = async (u) => {
    try {
      await authService.setUserStatus(u.id, !u.isActive);
      showSuccess(`${u.email} ${!u.isActive ? 'activated' : 'deactivated'}.`);
      await loadUsers();
    } catch (err) {
      showError(extractErrorMessage(err));
    }
  };

  if (loading) return <LoadingSpinner message="Loading users..." />;

  const filtered = users.filter((u) => {
    const q = search.trim().toLowerCase();
    if (!q) return true;
    return (
      u.firstName.toLowerCase().includes(q) ||
      u.lastName.toLowerCase().includes(q) ||
      u.email.toLowerCase().includes(q)
    );
  });

  return (
    <div>
      <div className="page-header">
        <div>
          <h1 className="page-title">User Management</h1>
          <p className="page-subtitle">View registered accounts and manage account status</p>
        </div>
        <input
          className="form-control"
          style={{ maxWidth: '280px' }}
          placeholder="Search name or email..."
          value={search}
          onChange={(e) => setSearch(e.target.value)}
        />
      </div>

      <div className="table-wrap">
        <table className="data-table">
          <thead>
            <tr>
              <th>Name</th>
              <th>Email</th>
              <th>Role</th>
              <th>Status</th>
              <th>Joined</th>
              <th>Action</th>
            </tr>
          </thead>
          <tbody>
            {filtered.map((u) => (
              <tr key={u.id}>
                <td><strong>{u.firstName} {u.lastName}</strong></td>
                <td>{u.email}</td>
                <td><StatusBadge label={u.role} /></td>
                <td><StatusBadge label={u.isActive ? 'Active' : 'Inactive'} /></td>
                <td>{formatDate(u.createdAt)}</td>
                <td>
                  <button
                    type="button"
                    className={`btn btn-sm ${u.isActive ? 'btn-outline' : 'btn-primary'}`}
                    onClick={() => toggleStatus(u)}
                  >
                    {u.isActive ? 'Deactivate' : 'Activate'}
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}
