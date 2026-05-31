import { useEffect, useMemo, useState } from 'react';
import { Banknote, CheckCircle2, CircleDollarSign, Plus, RefreshCw, XCircle } from 'lucide-react';
import { createPayment, getPayments, updatePaymentStatus } from '../api/client.js';

const currency = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' });

export default function Payments() {
  const [payments, setPayments] = useState([]);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const [form, setForm] = useState({
    amount: 149,
    method: 'Card',
    currency: 'USD',
  });

  async function loadPayments() {
    setLoading(true);
    setError('');
    try {
      setPayments(await getPayments());
    } catch {
      setError('Payments could not be loaded. Confirm Payments.Api is running on port 5190.');
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    loadPayments();
  }, []);

  const metrics = useMemo(() => {
    const totalValue = payments.reduce((sum, payment) => sum + Number(payment.amount || 0), 0);
    const settled = payments.filter((payment) => payment.status.toLowerCase() === 'settled').length;
    return { totalValue, settled };
  }, [payments]);

  async function handleSubmit(event) {
    event.preventDefault();
    setSaving(true);
    setError('');
    try {
      await createPayment({
        orderId: crypto.randomUUID(),
        amount: Number(form.amount),
        currency: form.currency,
        method: form.method,
      });
      setForm({ amount: 149, method: 'Card', currency: 'USD' });
      await loadPayments();
    } catch {
      setError('Payment could not be created.');
    } finally {
      setSaving(false);
    }
  }

  async function handleStatus(payment, status) {
    setError('');
    try {
      const updated = await updatePaymentStatus(payment.id, status);
      setPayments((current) => current.map((item) => (item.id === updated.id ? updated : item)));
    } catch {
      setError('Payment status could not be updated.');
    }
  }

  return (
    <section className="page">
      <div className="page-heading">
        <div>
          <h1>Payments</h1>
          <p>Payment authorization and settlement through the standalone Payments.Api service</p>
        </div>
        <button className="secondary-button" type="button" onClick={loadPayments}>
          <RefreshCw size={17} />
          <span>Refresh</span>
        </button>
      </div>

      <div className="metric-grid">
        <article className="metric-card">
          <Banknote size={22} />
          <span>Total payments</span>
          <strong>{payments.length}</strong>
        </article>
        <article className="metric-card">
          <CircleDollarSign size={22} />
          <span>Payment value</span>
          <strong>{currency.format(metrics.totalValue)}</strong>
        </article>
        <article className="metric-card">
          <CheckCircle2 size={22} />
          <span>Settled</span>
          <strong>{metrics.settled}</strong>
        </article>
      </div>

      <div className="operations-layout">
        <form className="form-card compact-form" onSubmit={handleSubmit}>
          <div className="auth-card">
            <h2>New payment</h2>
            <p>Create a payment and emit a payment.created integration event.</p>
          </div>
          <label>
            Amount
            <input type="number" min="1" step="0.01" value={form.amount} onChange={(event) => setForm({ ...form, amount: event.target.value })} required />
          </label>
          <label>
            Method
            <select value={form.method} onChange={(event) => setForm({ ...form, method: event.target.value })}>
              <option>Card</option>
              <option>Transfer</option>
              <option>Wallet</option>
            </select>
          </label>
          <label>
            Currency
            <input value={form.currency} onChange={(event) => setForm({ ...form, currency: event.target.value })} required />
          </label>
          <button type="submit" disabled={saving}>
            <Plus size={17} />
            <span>{saving ? 'Creating' : 'Create payment'}</span>
          </button>
        </form>

        <div className="table-wrap">
          {error && <p className="error">{error}</p>}
          {loading ? (
            <div className="skeleton-stack" aria-label="Loading payments">
              <span />
              <span />
              <span />
            </div>
          ) : (
            <table>
              <thead>
                <tr>
                  <th>Reference</th>
                  <th>Method</th>
                  <th>Status</th>
                  <th>Amount</th>
                  <th>Action</th>
                </tr>
              </thead>
              <tbody>
                {payments.map((payment) => (
                  <tr key={payment.id}>
                    <td>
                      <strong>{payment.reference}</strong>
                      <span className="muted-cell">{payment.orderId.slice(0, 8)}</span>
                    </td>
                    <td>{payment.method}</td>
                    <td><span className={`status-pill ${payment.status.toLowerCase()}`}>{payment.status}</span></td>
                    <td>{currency.format(Number(payment.amount))}</td>
                    <td>
                      <div className="inline-actions">
                        <button className="secondary-button" type="button" onClick={() => handleStatus(payment, 'Settled')}>
                          <CheckCircle2 size={17} />
                          <span>Settle</span>
                        </button>
                        <button className="secondary-button" type="button" onClick={() => handleStatus(payment, 'Failed')}>
                          <XCircle size={17} />
                          <span>Fail</span>
                        </button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </div>
      </div>
    </section>
  );
}
