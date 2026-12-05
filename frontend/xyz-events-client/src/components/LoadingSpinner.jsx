export default function LoadingSpinner({ message = 'Loading...' }) {
  return (
    <div style={{ padding: '3rem 1rem', textAlign: 'center', color: 'var(--color-text-muted)' }}>
      <div
        style={{
          width: '32px',
          height: '32px',
          margin: '0 auto 0.75rem',
          border: '3px solid var(--color-border)',
          borderTopColor: 'var(--color-primary)',
          borderRadius: '50%',
          animation: 'spin 0.8s linear infinite',
        }}
      />
      <style>{`@keyframes spin { to { transform: rotate(360deg); } }`}</style>
      <p style={{ fontSize: '0.9rem' }}>{message}</p>
    </div>
  );
}
