import { useEffect, useMemo, useState } from 'react';
import { ArrowDownUp, Boxes, ChevronLeft, ChevronRight, CircleDollarSign, Filter, PackageOpen, Plus, RefreshCw, Search, TriangleAlert } from 'lucide-react';
import { Link } from 'react-router-dom';
import { getProducts, getProductStats } from '../api/client.js';
import { useAuth } from '../state/AuthContext.jsx';

const currency = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' });
const PAGE_SIZE = 5;

function getInventoryStatus(product) {
  if (product.quantity === 0) {
    return 'Out';
  }

  if (product.quantity <= 10) {
    return 'Low';
  }

  return 'Healthy';
}

export default function Products() {
  const { isAdmin } = useAuth();
  const [products, setProducts] = useState([]);
  const [pagedResult, setPagedResult] = useState({
    pageNumber: 1,
    pageSize: PAGE_SIZE,
    totalCount: 0,
    totalPages: 0,
    hasPreviousPage: false,
    hasNextPage: false,
  });
  const [stats, setStats] = useState({
    totalProducts: 0,
    totalQuantity: 0,
    totalInventoryValue: 0,
    lowStockProducts: 0,
    outOfStockProducts: 0,
    distinctColours: 0,
  });
  const [colour, setColour] = useState('');
  const [searchTerm, setSearchTerm] = useState('');
  const [stockFilter, setStockFilter] = useState('all');
  const [sortBy, setSortBy] = useState('name');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  async function loadProducts(pageNumber = 1, nextColour = colour) {
    setLoading(true);
    setError('');
    try {
      const [productPage, productStats] = await Promise.all([
        getProducts({
          colour: nextColour,
          search: searchTerm.trim(),
          sortBy,
          sortDirection: sortBy === 'name' ? 'asc' : 'desc',
          pageNumber,
          pageSize: PAGE_SIZE,
        }),
        getProductStats(),
      ]);

      setProducts(productPage.items);
      setPagedResult(productPage);
      setStats(productStats);
    } catch {
      setError('Products could not be loaded.');
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    const timeoutId = window.setTimeout(() => {
      loadProducts(1, colour.trim());
    }, 250);

    return () => window.clearTimeout(timeoutId);
  }, [searchTerm, sortBy]);

  function handleFilter(event) {
    event.preventDefault();
    loadProducts(1, colour.trim());
  }

  const visibleProducts = useMemo(() => {
    return products
      .filter((product) => {
        const status = getInventoryStatus(product).toLowerCase();
        const matchesStock = stockFilter === 'all' || status === stockFilter;

        return matchesStock;
      });
  }, [products, stockFilter]);

  return (
    <section className="page catalog-page">
      <div className="page-heading">
        <div>
          <h1>Product Catalog</h1>
          <p>{pagedResult.totalCount} matching products, {stats.totalProducts} total tracked across {stats.distinctColours} colours</p>
        </div>
        <div className="page-actions">
          <button className="secondary-button" type="button" onClick={() => loadProducts(pagedResult.pageNumber, colour.trim())}>
            <RefreshCw size={17} />
            <span>Refresh</span>
          </button>
          {isAdmin && (
            <Link className="primary-link" to="/products/create">
              <Plus size={17} />
              <span>New product</span>
            </Link>
          )}
        </div>
      </div>

      <div className="metric-grid">
        <article className="metric-card">
          <Boxes size={22} />
          <span>Total units</span>
          <strong>{stats.totalQuantity.toLocaleString()}</strong>
        </article>
        <article className="metric-card">
          <CircleDollarSign size={22} />
          <span>Stock value</span>
          <strong>{currency.format(stats.totalInventoryValue)}</strong>
        </article>
        <article className="metric-card warning">
          <TriangleAlert size={22} />
          <span>Low stock</span>
          <strong>{stats.lowStockProducts}</strong>
        </article>
      </div>

      <div className="toolbar">
        <div className="search-box">
          <Search size={18} />
          <input placeholder="Search catalog" value={searchTerm} onChange={(event) => setSearchTerm(event.target.value)} />
        </div>
        <form className="filter-form" onSubmit={handleFilter}>
          <Filter size={18} />
          <input placeholder="Colour" value={colour} onChange={(event) => setColour(event.target.value)} />
          <button type="submit">Apply</button>
          <button type="button" onClick={() => { setColour(''); loadProducts(1, ''); }}>Clear</button>
        </form>
        <label className="select-shell">
          <TriangleAlert size={18} />
          <select value={stockFilter} onChange={(event) => setStockFilter(event.target.value)}>
            <option value="all">All stock</option>
            <option value="healthy">Healthy</option>
            <option value="low">Low</option>
            <option value="out">Out</option>
          </select>
        </label>
        <label className="select-shell">
          <ArrowDownUp size={18} />
          <select value={sortBy} onChange={(event) => setSortBy(event.target.value)}>
            <option value="name">Name</option>
            <option value="price">Price</option>
            <option value="quantity">Quantity</option>
          </select>
        </label>
      </div>

      {error && <p className="error">{error}</p>}
      {loading ? (
        <div className="skeleton-stack" aria-label="Loading products">
          <span />
          <span />
          <span />
        </div>
      ) : visibleProducts.length === 0 ? (
        <div className="empty-state">
          <PackageOpen size={44} />
          <h2>No products found</h2>
          <p>Adjust the current filters or create a product for this catalog.</p>
          {isAdmin && (
            <Link className="primary-link" to="/products/create">
              <Plus size={17} />
              <span>New product</span>
            </Link>
          )}
        </div>
      ) : (
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Name</th>
                <th>Description</th>
                <th>Colour</th>
                <th>Price</th>
                <th>Quantity</th>
              </tr>
            </thead>
            <tbody>
              {visibleProducts.map((product) => {
                const status = getInventoryStatus(product);

                return (
                <tr key={product.id}>
                  <td>
                    <strong>{product.name}</strong>
                    <span className="muted-cell">{product.id.slice(0, 8)}</span>
                  </td>
                  <td>{product.description}</td>
                  <td><span className="badge">{product.colour}</span></td>
                  <td>{currency.format(Number(product.price))}</td>
                  <td>
                    <span className={`status-pill ${status.toLowerCase()}`}>{status}</span>
                    <span className="muted-cell">{product.quantity} units</span>
                  </td>
                </tr>
                );
              })}
            </tbody>
          </table>
          <div className="pagination-bar">
            <p>
              Showing page {pagedResult.pageNumber} of {Math.max(pagedResult.totalPages, 1)}
              <span>{pagedResult.pageSize} products per page</span>
            </p>
            <div className="pagination-actions">
              <button
                className="secondary-button"
                type="button"
                disabled={!pagedResult.hasPreviousPage}
                onClick={() => loadProducts(pagedResult.pageNumber - 1, colour.trim())}
              >
                <ChevronLeft size={17} />
                <span>Previous</span>
              </button>
              <button
                className="secondary-button"
                type="button"
                disabled={!pagedResult.hasNextPage}
                onClick={() => loadProducts(pagedResult.pageNumber + 1, colour.trim())}
              >
                <span>Next</span>
                <ChevronRight size={17} />
              </button>
            </div>
          </div>
        </div>
      )}
    </section>
  );
}
