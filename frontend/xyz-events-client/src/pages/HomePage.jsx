import { APP_NAME } from '../utils/constants';

export default function HomePage() {
  return (
    <section className="card">
      <h1 style={{ marginBottom: '0.5rem' }}>{APP_NAME}</h1>
      <p style={{ color: 'var(--color-text-muted)' }}>
        Phase 1 frontend foundation is ready. React Router, Axios, Lucide React, and Recharts are configured.
      </p>
    </section>
  );
}
