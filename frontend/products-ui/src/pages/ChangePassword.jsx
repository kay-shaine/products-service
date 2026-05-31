import { useState } from 'react';
import { ArrowLeft, KeyRound, ShieldCheck } from 'lucide-react';
import { Link } from 'react-router-dom';
import { changePassword } from '../api/client.js';

export default function ChangePassword() {
  const [form, setForm] = useState({ currentPassword: '', newPassword: '' });
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [saved, setSaved] = useState(false);

  async function handleSubmit(event) {
    event.preventDefault();
    setLoading(true);
    setError('');
    setSaved(false);

    try {
      await changePassword(form);
      setForm({ currentPassword: '', newPassword: '' });
      setSaved(true);
    } catch (requestError) {
      setError(requestError.response?.data?.detail || requestError.response?.data?.title || 'Password could not be changed.');
    } finally {
      setLoading(false);
    }
  }

  return (
    <section className="page settings-page">
      <div className="page-heading">
        <div>
          <Link className="back-link" to="/products">
            <ArrowLeft size={17} />
            <span>Catalog</span>
          </Link>
          <h1>Security Settings</h1>
          <p>Change your password and rotate your active session credentials.</p>
        </div>
      </div>
      <form className="form-card settings-form" onSubmit={handleSubmit}>
        <div className="settings-icon"><ShieldCheck size={24} /></div>
        <label>
          Current password
          <span className="input-shell">
            <KeyRound size={18} />
            <input type="password" value={form.currentPassword} onChange={(event) => setForm({ ...form, currentPassword: event.target.value })} />
          </span>
        </label>
        <label>
          New password
          <span className="input-shell">
            <KeyRound size={18} />
            <input type="password" value={form.newPassword} onChange={(event) => setForm({ ...form, newPassword: event.target.value })} />
          </span>
          <small>Use at least 12 characters with upper, lower, number, and special characters.</small>
        </label>
        {error && <p className="error">{error}</p>}
        {saved && <p className="success-message">Password changed. Sign in again if another device prompts for a fresh session.</p>}
        <button disabled={loading || !form.currentPassword || !form.newPassword} type="submit">
          {loading ? 'Saving...' : 'Change password'}
        </button>
      </form>
    </section>
  );
}
