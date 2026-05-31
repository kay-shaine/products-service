import { useState } from 'react';
import { ArrowLeft, KeyRound, Mail } from 'lucide-react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { resetPassword } from '../api/client.js';

export default function ResetPassword() {
  const navigate = useNavigate();
  const { state } = useLocation();
  const [form, setForm] = useState({
    email: state?.email || 'admin@products.local',
    resetToken: state?.resetToken || '',
    newPassword: '',
  });
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  async function handleSubmit(event) {
    event.preventDefault();
    setLoading(true);
    setError('');

    try {
      await resetPassword(form);
      navigate('/login', { replace: true });
    } catch (requestError) {
      setError(requestError.response?.data?.detail || requestError.response?.data?.title || 'Password could not be reset.');
    } finally {
      setLoading(false);
    }
  }

  return (
    <section className="auth-panel auth-layout narrow-auth">
      <div className="auth-copy">
        <div className="brand-large"><KeyRound size={34} /></div>
        <h1>Set New Password</h1>
        <p>Use the reset token before it expires, then sign in with the new password.</p>
      </div>
      <form onSubmit={handleSubmit} className="form-card auth-card">
        <Link className="back-link" to="/forgot-password">
          <ArrowLeft size={17} />
          <span>Forgot password</span>
        </Link>
        <div>
          <h2>Reset password</h2>
          <p>New passwords need 12 characters with upper, lower, number, and special characters.</p>
        </div>
        <label>
          Email
          <span className="input-shell">
            <Mail size={18} />
            <input type="email" value={form.email} onChange={(event) => setForm({ ...form, email: event.target.value })} />
          </span>
        </label>
        <label>
          Reset token
          <textarea value={form.resetToken} onChange={(event) => setForm({ ...form, resetToken: event.target.value })} />
        </label>
        <label>
          New password
          <span className="input-shell">
            <KeyRound size={18} />
            <input type="password" value={form.newPassword} onChange={(event) => setForm({ ...form, newPassword: event.target.value })} />
          </span>
        </label>
        {error && <p className="error">{error}</p>}
        <button disabled={loading || !form.email || !form.resetToken || !form.newPassword} type="submit">
          {loading ? 'Resetting...' : 'Reset password'}
        </button>
      </form>
    </section>
  );
}
