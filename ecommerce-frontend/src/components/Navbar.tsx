import { Link, useLocation } from 'react-router-dom';
import { ShoppingCart, User, LogOut, LayoutDashboard, Search } from 'lucide-react';
import { useAuth } from '../context/AuthContext';
import { useCart } from '../context/CartContext';
import { useState } from 'react';
import { useNavigate } from 'react-router-dom';

export default function Navbar() {
    const { user, isAdmin, logout } = useAuth();
    const { itemCount } = useCart();
    const location = useLocation();
    const navigate = useNavigate();
    const [search, setSearch] = useState('');

    const handleSearch = (e: React.FormEvent) => {
        e.preventDefault();
        if (search.trim()) navigate(`/products?search=${encodeURIComponent(search.trim())}`);
    };

    return (
        <nav className="navbar" aria-label="Store navigation">
            <div className="container navbar-inner">
                <Link to="/" className="navbar-logo">ShopVault</Link>

                <div className="navbar-links">
                    <Link to="/products" className={`navbar-link ${location.pathname === '/products' ? 'active' : ''}`}>
                        Products
                    </Link>
                </div>

                <div className="navbar-actions">
                    <form onSubmit={handleSearch} className="search-input navbar-search" role="search">
                        <Search size={16} />
                        <input
                            type="search"
                            aria-label="Search products"
                            placeholder="Search products..."
                            value={search}
                            onChange={(e) => setSearch(e.target.value)}
                        />
                    </form>

                    <Link to="/cart" className="btn btn-ghost cart-badge" aria-label={`Cart, ${itemCount} ${itemCount === 1 ? 'item' : 'items'}`}>
                        <ShoppingCart size={20} />
                        {itemCount > 0 && <span className="count">{itemCount}</span>}
                    </Link>

                    {user ? (
                        <>
                            {isAdmin && (
                                <Link to="/admin" className="btn btn-ghost" title="Admin Dashboard">
                                    <LayoutDashboard size={20} />
                                </Link>
                            )}
                            <Link to="/account/orders" className="btn btn-ghost" title="My Account">
                                <User size={20} />
                            </Link>
                            <button onClick={logout} className="btn btn-ghost" title="Logout">
                                <LogOut size={20} />
                            </button>
                        </>
                    ) : (
                        <Link to="/login" className="btn btn-primary btn-sm">Sign In</Link>
                    )}
                </div>
            </div>
        </nav>
    );
}
