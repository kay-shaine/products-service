import { useState } from 'react';
import { ArrowLeft, Mail, RotateCcw } from 'lucide-react';
import { Link } from 'react-router-dom';
import { forgotPassword } from '../api/client.js';

export default function ForgotPassword() {
  const [email, setEmail] = useState('admin@products.local');
  const [loading, setLoading] = useState(false);
  const [result, setResult] = useState(null);
  const [error, setError] = useState('');

  async function handleSubmit(event) {
    event.preventDefault();
    setLoading(true);
    setError('');
    setResult(null);

    try {
      setResult(await forgotPassword(email));
    } catch {
      setError('Password reset could not be started.');
    } finally {
      setLoading(false);
    }
  }

  return (
    <section className="auth-panel auth-layout narrow-auth">
      <div className="auth-copy">
        <div className="brand-large"><RotateCcw size={34} /></div>
        <h1>Recover Access</h1>
        <p>Request a short-lived reset token for the account email.</p>
      </div>
      <form onSubmit={handleSubmit} className="form-card auth-card">
        <Link className="back-link" to="/login">
          <ArrowLeft size={17} />
          <span>Sign in</span>
        </Link>
        <div>
          <h2>Forgot password</h2>
          <p>Development mode returns the reset token so you can test the flow locally.</p>
        </div>
        <label>
          Email
          <span className="input-shell">
            <Mail size={18} />
            <input type="email" value={email} onChange={(event) => setEmail(event.target.value)} />
          </span>
        </label>
        {error && <p className="error">{error}</p>}
        {result && (
          <div className="success-panel">
            <strong>{result.message}</strong>
            {result.resetToken && (
              <>
                <small>Reset token</small>
                <code>{result.resetToken}</code>
                <Link className="primary-link" to="/reset-password" state={{ email, resetToken: result.resetToken }}>
                  Continue reset
                </Link>
              </>
            )}
          </div>
        )}
        <button disabled={loading || !email} type="submit">{loading ? 'Sending...' : 'Send reset token'}</button>
      </form>
    </section>
  );
}
