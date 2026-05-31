import { useEffect, useMemo, useState } from 'react';
import { ClipboardList, Plus, RefreshCw, ShoppingCart, Truck, TriangleAlert } from 'lucide-react';
import { createOrder, getOrders, updateOrderStatus } from '../api/client.js';

const currency = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' });

export default function Orders() {
  const [orders, setOrders] = useState([]);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const [form, setForm] = useState({
    customerName: '',
    customerEmail: '',
    productName: '',
    quantity: 1,
    unitPrice: 99,
  });

  async function loadOrders() {
    setLoading(true);
    setError('');
    try {
      setOrders(await getOrders());
    } catch {
      setError('Orders could not be loaded. Confirm Orders.Api is running on port 5180.');
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    loadOrders();
  }, []);

  const metrics = useMemo(() => {
    const totalValue = orders.reduce((sum, order) => sum + Number(order.totalAmount || 0), 0);
    const pending = orders.filter((order) => order.status.toLowerCase() === 'pending').length;
    return { totalValue, pending };
  }, [orders]);

  async function handleSubmit(event) {
    event.preventDefault();
    setSaving(true);
    setError('');
    try {
      await createOrder({
        customerName: form.customerName,
        customerEmail: form.customerEmail,
        lines: [
          {
            productId: crypto.randomUUID(),
            productName: form.productName,
            quantity: Number(form.quantity),
            unitPrice: Number(form.unitPrice),
          },
        ],
      });
      setForm({ customerName: '', customerEmail: '', productName: '', quantity: 1, unitPrice: 99 });
      await loadOrders();
    } catch {
      setError('Order could not be created.');
    } finally {
      setSaving(false);
    }
  }

  async function handleStatus(order, status) {
    setError('');
    try {
      const updated = await updateOrderStatus(order.id, status);
      setOrders((current) => current.map((item) => (item.id === updated.id ? updated : item)));
    } catch {
      setError('Order status could not be updated.');
    }
  }

  return (
    <section className="page">
      <div className="page-heading">
        <div>
          <h1>Orders</h1>
          <p>Operational order flow powered by the standalone Orders.Api service</p>
        </div>
        <button className="secondary-button" type="button" onClick={loadOrders}>
          <RefreshCw size={17} />
          <span>Refresh</span>
        </button>
      </div>

      <div className="metric-grid">
        <article className="metric-card">
          <ClipboardList size={22} />
          <span>Total orders</span>
          <strong>{orders.length}</strong>
        </article>
        <article className="metric-card">
          <ShoppingCart size={22} />
          <span>Order value</span>
          <strong>{currency.format(metrics.totalValue)}</strong>
        </article>
        <article className="metric-card warning">
          <TriangleAlert size={22} />
          <span>Pending</span>
          <strong>{metrics.pending}</strong>
        </article>
      </div>

      <div className="operations-layout">
        <form className="form-card compact-form" onSubmit={handleSubmit}>
          <div className="auth-card">
            <h2>New order</h2>
            <p>Create an order and emit an order.created integration event.</p>
          </div>
          <label>
            Customer name
            <input value={form.customerName} onChange={(event) => setForm({ ...form, customerName: event.target.value })} required />
          </label>
          <label>
            Customer email
            <input type="email" value={form.customerEmail} onChange={(event) => setForm({ ...form, customerEmail: event.target.value })} required />
          </label>
          <label>
            Product
            <input value={form.productName} onChange={(event) => setForm({ ...form, productName: event.target.value })} required />
          </label>
          <div className="form-grid">
            <label>
              Quantity
              <input type="number" min="1" value={form.quantity} onChange={(event) => setForm({ ...form, quantity: event.target.value })} required />
            </label>
            <label>
              Unit price
              <input type="number" min="1" step="0.01" value={form.unitPrice} onChange={(event) => setForm({ ...form, unitPrice: event.target.value })} required />
            </label>
          </div>
          <button type="submit" disabled={saving}>
            <Plus size={17} />
            <span>{saving ? 'Creating' : 'Create order'}</span>
          </button>
        </form>

        <div className="table-wrap">
          {error && <p className="error">{error}</p>}
          {loading ? (
            <div className="skeleton-stack" aria-label="Loading orders">
              <span />
              <span />
              <span />
            </div>
          ) : (
            <table>
              <thead>
                <tr>
                  <th>Order</th>
                  <th>Customer</th>
                  <th>Status</th>
                  <th>Total</th>
                  <th>Action</th>
                </tr>
              </thead>
              <tbody>
                {orders.map((order) => (
                  <tr key={order.id}>
                    <td>
                      <strong>{order.orderNumber}</strong>
                      <span className="muted-cell">{order.lines.length} line item(s)</span>
                    </td>
                    <td>
                      {order.customerName}
                      <span className="muted-cell">{order.customerEmail}</span>
                    </td>
                    <td><span className={`status-pill ${order.status.toLowerCase()}`}>{order.status}</span></td>
                    <td>{currency.format(Number(order.totalAmount))}</td>
                    <td>
                      <button className="secondary-button" type="button" onClick={() => handleStatus(order, 'Fulfilled')}>
                        <Truck size={17} />
                        <span>Fulfill</span>
                      </button>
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
