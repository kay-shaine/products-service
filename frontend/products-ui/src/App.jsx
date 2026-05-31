import { Banknote, Boxes, ClipboardList, KeyRound, LogOut, PlusCircle, Search, ShieldCheck } from 'lucide-react';
import { Link, NavLink, Outlet, useNavigate } from 'react-router-dom';
import { useAuth } from './state/AuthContext.jsx';

export default function App() {
  const { isAdmin, role, token, username, logout } = useAuth();
  const navigate = useNavigate();

  function handleLogout() {
    logout();
    navigate('/login');
  }

  return (
    <div className="app-shell">
      <header className="topbar" aria-label="Primary navigation">
        <Link className="brand" to="/products">
          <span className="brand-mark"><Boxes size={22} /></span>
          <span>Products</span>
        </Link>
        {token && (
          <nav className="nav-actions">
            <NavLink to="/products" className={({ isActive }) => (isActive ? 'nav-link active' : 'nav-link')}>
              <Search size={17} />
              <span>Catalog</span>
            </NavLink>
            <NavLink to="/orders" className={({ isActive }) => (isActive ? 'nav-link active' : 'nav-link')}>
              <ClipboardList size={17} />
              <span>Orders</span>
            </NavLink>
            <NavLink to="/payments" className={({ isActive }) => (isActive ? 'nav-link active' : 'nav-link')}>
              <Banknote size={17} />
              <span>Payments</span>
            </NavLink>
            {isAdmin && (
              <NavLink to="/products/create" className={({ isActive }) => (isActive ? 'nav-link active' : 'nav-link')}>
                <PlusCircle size={17} />
                <span>Create</span>
              </NavLink>
            )}
            <NavLink to="/change-password" className={({ isActive }) => (isActive ? 'nav-link active' : 'nav-link')} title="Change password">
              <KeyRound size={17} />
              <span>Password</span>
            </NavLink>
            <span className="user-chip" title={`${username} - ${role}`}>
              {isAdmin ? <ShieldCheck size={17} /> : username.slice(0, 1).toUpperCase()}
            </span>
            <button className="icon-button" type="button" onClick={handleLogout} title="Sign out" aria-label="Sign out">
              <LogOut size={18} />
            </button>
          </nav>
        )}
      </header>
      <main>
        <Outlet />
      </main>
    </div>
  );
}
