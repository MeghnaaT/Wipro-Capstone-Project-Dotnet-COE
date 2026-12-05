import { useEffect, useState } from 'react';
import { Plus } from 'lucide-react';
import { categoryService } from '../../services/categoryService';
import { useToast } from '../../hooks/useToast';
import { extractErrorMessage } from '../../utils/formatters';
import LoadingSpinner from '../../components/LoadingSpinner';

export default function AdminSettingsPage() {
  const { showSuccess, showError } = useToast();
  const [categories, setCategories] = useState([]);
  const [loading, setLoading] = useState(true);
  const [form, setForm] = useState({ name: '', description: '' });
  const [saving, setSaving] = useState(false);

  const loadCategories = async () => {
    setLoading(true);
    try {
      setCategories(await categoryService.getCategories());
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadCategories();
  }, []);

  const handleCreateCategory = async (e) => {
    e.preventDefault();
    if (!form.name.trim()) return;
    setSaving(true);
    try {
      await categoryService.createCategory({
        name: form.name.trim(),
        description: form.description.trim() || null,
      });
      showSuccess(`Category "${form.name.trim()}" created.`);
      setForm({ name: '', description: '' });
      await loadCategories();
    } catch (err) {
      showError(extractErrorMessage(err));
    } finally {
      setSaving(false);
    }
  };

  if (loading) return <LoadingSpinner message="Loading platform settings..." />;

  return (
    <div>
      <div className="page-header">
        <div>
          <h1 className="page-title">Platform Settings</h1>
          <p className="page-subtitle">Manage event categories and system configuration</p>
        </div>
      </div>

      <div className="grid grid-2">
        <div className="card">
          <h2 style={{ fontSize: '1.08rem', fontWeight: 600, marginBottom: '1rem' }}>Add Event Category</h2>
          <form onSubmit={handleCreateCategory}>
            <div className="form-group">
              <label className="form-label" htmlFor="cat-name">Category Name</label>
              <input
                id="cat-name"
                className="form-control"
                value={form.name}
                onChange={(e) => setForm({ ...form, name: e.target.value })}
                required
              />
            </div>
            <div className="form-group">
              <label className="form-label" htmlFor="cat-desc">Description</label>
              <input
                id="cat-desc"
                className="form-control"
                value={form.description}
                onChange={(e) => setForm({ ...form, description: e.target.value })}
              />
            </div>
            <button type="submit" className="btn btn-primary" disabled={saving}>
              <Plus size={16} /> {saving ? 'Adding...' : 'Add Category'}
            </button>
          </form>
        </div>

        <div className="card">
          <h2 style={{ fontSize: '1.08rem', fontWeight: 600, marginBottom: '1rem' }}>Active Categories ({categories.length})</h2>
          <ul style={{ listStyle: 'none', display: 'flex', flexDirection: 'column', gap: '0.65rem' }}>
            {categories.map((c) => (
              <li
                key={c.categoryId}
                style={{
                  padding: '0.65rem 0.85rem',
                  border: '1px solid var(--color-border)',
                  borderRadius: 'var(--radius-md)',
                }}
              >
                <div style={{ fontWeight: 600 }}>{c.name}</div>
                {c.description && <div style={{ fontSize: '0.84rem', color: 'var(--color-text-muted)' }}>{c.description}</div>}
              </li>
            ))}
          </ul>
        </div>
      </div>
    </div>
  );
}
