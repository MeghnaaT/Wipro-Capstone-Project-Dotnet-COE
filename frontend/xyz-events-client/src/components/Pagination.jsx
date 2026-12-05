import { ChevronLeft, ChevronRight } from 'lucide-react';

export default function Pagination({ pageNumber, totalPages, onPageChange }) {
  if (!totalPages || totalPages <= 1) return null;

  return (
    <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'center', gap: '0.75rem', marginTop: '1.5rem' }}>
      <button
        type="button"
        className="btn btn-outline btn-sm"
        disabled={pageNumber <= 1}
        onClick={() => onPageChange(pageNumber - 1)}
      >
        <ChevronLeft size={16} /> Previous
      </button>
      <span style={{ fontSize: '0.88rem', color: 'var(--color-text-muted)' }}>
        Page <strong>{pageNumber}</strong> of <strong>{totalPages}</strong>
      </span>
      <button
        type="button"
        className="btn btn-outline btn-sm"
        disabled={pageNumber >= totalPages}
        onClick={() => onPageChange(pageNumber + 1)}
      >
        Next <ChevronRight size={16} />
      </button>
    </div>
  );
}
