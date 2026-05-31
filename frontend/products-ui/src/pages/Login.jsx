import { useState } from 'react';
import { Boxes, LockKeyhole, UserRound } from 'lucide-react';
import { Link, useNavigate } from 'react-router-dom';
import { login as loginRequest } from '../api/client.js';
import { useAuth } from '../state/AuthContext.jsx';

export default function Login() {
  const navigate = useNavigate();
  const { login } = useAuth();
  const [form, setForm] = useState({ username: 'admin', password: 'Password123!' });
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  async function handleSubmit(event) {
    event.preventDefault();
    setLoading(true);
    setError('');

    try {
      const response = await loginRequest(form);
      login(response);
      navigate('/products');
    } catch {
      setError('Unable to sign in with those credentials.');
    } finally {
      setLoading(false);
    }
  }

  return (
    <section className="auth-panel auth-layout">
      <div className="auth-copy">
        <div className="brand-large"><Boxes size={34} /></div>
        <h1>Products Management</h1>
        <p>Inventory visibility, product creation, and catalog filtering in one focused workspace.</p>
      </div>
      <form onSubmit={handleSubmit} className="form-card auth-card">
        <div>
          <h2>Sign in</h2>
          <p>Use your seeded admin account.</p>
        </div>
        <label>
          Username
          <span className="input-shell">
            <UserRound size={18} />
            <input value={form.username} onChange={(event) => setForm({ ...form, username: event.target.value })} />
          </span>
        </label>
        <label>
          Password
          <span className="input-shell">
            <LockKeyhole size={18} />
            <input type="password" value={form.password} onChange={(event) => setForm({ ...form, password: event.target.value })} />
          </span>
        </label>
        {error && <p className="error">{error}</p>}
        <button disabled={loading} type="submit">{loading ? 'Signing in...' : 'Sign in'}</button>
        <Link className="form-link" to="/forgot-password">Forgot password?</Link>
      </form>
    </section>
  );
}
