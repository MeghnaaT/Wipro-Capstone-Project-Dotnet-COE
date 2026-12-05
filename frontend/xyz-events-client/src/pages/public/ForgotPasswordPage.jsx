import { useState } from 'react';
import { KeyRound } from 'lucide-react';
import { Link, useNavigate } from 'react-router-dom';
import { authService } from '../../services/authService';
import { useToast } from '../../hooks/useToast';
import { extractErrorMessage } from '../../utils/formatters';

export default function ForgotPasswordPage() {
  const { showSuccess, showError } = useToast();
  const navigate = useNavigate();

  const [step, setStep] = useState('request'); // 'request' | 'reset'
  const [email, setEmail] = useState('');
  const [token, setToken] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');
  const [submitting, setSubmitting] = useState(false);

  const handleRequest = async (e) => {
    e.preventDefault();
    setError('');
    setMessage('');
    setSubmitting(true);
    try {
      const res = await authService.forgotPassword(email.trim());
      setMessage(res.message);
      showSuccess('Reset instructions processed.');
      setStep('reset');
    } catch (err) {
      const msg = extractErrorMessage(err);
      setError(msg);
      showError(msg);
    } finally {
      setSubmitting(false);
    }
  };

  const handleReset = async (e) => {
    e.preventDefault();
    setError('');
    if (newPassword.length < 8) {
      setError('New password must be at least 8 characters.');
      return;
    }
    setSubmitting(true);
    try {
      await authService.resetPassword({ email: email.trim(), token: token.trim(), newPassword });
      showSuccess('Password reset successfully! Please sign in.');
      navigate('/login');
    } catch (err) {
      const msg = extractErrorMessage(err, 'Invalid or expired reset token.');
      setError(msg);
      showError(msg);
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div style={{ maxWidth: '460px', margin: '2rem auto' }}>
      <div className="card">
        <h1 className="page-title" style={{ marginBottom: '0.25rem' }}>Password Recovery</h1>
        <p className="page-subtitle" style={{ marginBottom: '1.25rem' }}>
          {step === 'request'
            ? 'Enter your email address to request a password reset token.'
            : 'Enter your reset token and choose a new strong password.'}
        </p>

        {message && <div className="alert alert-info">{message}</div>}
        {error && <div className="alert alert-danger">{error}</div>}

        {step === 'request' ? (
          <form onSubmit={handleRequest}>
            <div className="form-group">
              <label className="form-label" htmlFor="fp-email">Email Address</label>
              <input
                id="fp-email"
                type="email"
                className="form-control"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                required
              />
            </div>
            <button type="submit" className="btn btn-primary" style={{ width: '100%' }} disabled={submitting}>
              <KeyRound size={16} />
              {submitting ? 'Sending...' : 'Request Reset'}
            </button>
          </form>
        ) : (
          <form onSubmit={handleReset}>
            <div className="form-group">
              <label className="form-label" htmlFor="fp-token">Reset Token</label>
              <input
                id="fp-token"
                className="form-control"
                value={token}
                onChange={(e) => setToken(e.target.value)}
                required
              />
            </div>
            <div className="form-group">
              <label className="form-label" htmlFor="fp-newpw">New Password</label>
              <input
                id="fp-newpw"
                type="password"
                className="form-control"
                value={newPassword}
                onChange={(e) => setNewPassword(e.target.value)}
                required
              />
            </div>
            <button type="submit" className="btn btn-primary" style={{ width: '100%' }} disabled={submitting}>
              {submitting ? 'Resetting...' : 'Reset Password'}
            </button>
          </form>
        )}

        <div style={{ marginTop: '1.25rem', display: 'flex', justifyContent: 'space-between', fontSize: '0.86rem' }}>
          <Link to="/login" style={{ color: 'var(--color-primary)' }}>Back to Sign In</Link>
          {step === 'request' && (
            <button
              type="button"
              onClick={() => setStep('reset')}
              style={{ background: 'none', border: 'none', color: 'var(--color-text-muted)', cursor: 'pointer' }}
            >
              Already have a token?
            </button>
          )}
        </div>
      </div>
    </div>
  );
}
