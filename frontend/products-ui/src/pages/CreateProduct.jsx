import { useState } from 'react';
import { ArrowLeft, Check, PackagePlus } from 'lucide-react';
import { Link } from 'react-router-dom';
import { useNavigate } from 'react-router-dom';
import { createProduct } from '../api/client.js';

const initialForm = {
  name: '',
  description: '',
  colour: '',
  price: '',
  quantity: '',
};

const colourPresets = ['Red', 'Blue', 'Black', 'White', 'Green', 'Yellow'];

function getFieldErrors(form) {
  return {
    name: form.name.trim() ? '' : 'Name is required.',
    colour: form.colour.trim() ? '' : 'Colour is required.',
    price: Number(form.price) > 0 ? '' : 'Price must be greater than zero.',
    quantity: Number(form.quantity) >= 0 && form.quantity !== '' ? '' : 'Quantity cannot be negative.',
  };
}

export default function CreateProduct() {
  const navigate = useNavigate();
  const [form, setForm] = useState(initialForm);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const fieldErrors = getFieldErrors(form);
  const isValid = Object.values(fieldErrors).every((message) => !message);

  async function handleSubmit(event) {
    event.preventDefault();
    if (!isValid) {
      setError('Please resolve the highlighted fields.');
      return;
    }

    setLoading(true);
    setError('');

    try {
      await createProduct({
        ...form,
        price: Number(form.price),
        quantity: Number(form.quantity),
      });
      navigate('/products');
    } catch (requestError) {
      setError(requestError.response?.data?.title || 'Product could not be created.');
    } finally {
      setLoading(false);
    }
  }

  function updateField(field, value) {
    setForm((current) => ({ ...current, [field]: value }));
  }

  return (
    <section className="page create-layout">
      <div className="page-heading full-span">
        <div>
          <Link className="back-link" to="/products">
            <ArrowLeft size={17} />
            <span>Catalog</span>
          </Link>
          <h1>Create Product</h1>
          <p>Capture catalog details and inventory position.</p>
        </div>
      </div>

      <form className="form-card product-form" onSubmit={handleSubmit}>
        <label>
          Name
          <input required value={form.name} onChange={(event) => updateField('name', event.target.value)} />
          {fieldErrors.name && <small>{fieldErrors.name}</small>}
        </label>
        <label>
          Description
          <textarea value={form.description} onChange={(event) => updateField('description', event.target.value)} />
        </label>
        <label>
          Colour
          <input required value={form.colour} onChange={(event) => updateField('colour', event.target.value)} />
          {fieldErrors.colour && <small>{fieldErrors.colour}</small>}
        </label>
        <div className="swatch-row">
          {colourPresets.map((preset) => (
            <button
              className={form.colour === preset ? 'swatch selected' : 'swatch'}
              key={preset}
              type="button"
              onClick={() => updateField('colour', preset)}
              title={preset}
              aria-label={preset}
            >
              <span style={{ backgroundColor: preset.toLowerCase() }} />
            </button>
          ))}
        </div>
        <div className="form-grid">
          <label>
            Price
            <input required min="0.01" step="0.01" type="number" value={form.price} onChange={(event) => updateField('price', event.target.value)} />
            {fieldErrors.price && <small>{fieldErrors.price}</small>}
          </label>
          <label>
            Quantity
            <input required min="0" step="1" type="number" value={form.quantity} onChange={(event) => updateField('quantity', event.target.value)} />
            {fieldErrors.quantity && <small>{fieldErrors.quantity}</small>}
          </label>
        </div>
        {error && <p className="error">{error}</p>}
        <button disabled={loading || !isValid} type="submit">
          {loading ? 'Creating...' : 'Create product'}
        </button>
      </form>

      <aside className="preview-panel">
        <div className="preview-icon"><PackagePlus size={28} /></div>
        <h2>{form.name || 'New product'}</h2>
        <p>{form.description || 'Description appears here once entered.'}</p>
        <dl>
          <div>
            <dt>Colour</dt>
            <dd>{form.colour || '-'}</dd>
          </div>
          <div>
            <dt>Price</dt>
            <dd>{form.price ? `$${Number(form.price).toFixed(2)}` : '-'}</dd>
          </div>
          <div>
            <dt>Quantity</dt>
            <dd>{form.quantity || '0'}</dd>
          </div>
        </dl>
        {isValid && (
          <p className="ready-state">
            <Check size={17} />
            <span>Ready to submit</span>
          </p>
        )}
      </aside>
    </section>
  );
}
