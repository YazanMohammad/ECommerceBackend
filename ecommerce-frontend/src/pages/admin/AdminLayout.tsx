import { NavLink, Outlet, useNavigate } from 'react-router-dom';
import { LayoutDashboard, Package, ShoppingCart, Tag, Users, Star, Image, Ticket, Settings, ChevronLeft } from 'lucide-react';

const links = [
    { to: '/admin', icon: LayoutDashboard, label: 'Dashboard', end: true },
    { to: '/admin/products', icon: Package, label: 'Products' },
    { to: '/admin/orders', icon: ShoppingCart, label: 'Orders' },
    { to: '/admin/categories', icon: Tag, label: 'Categories' },
    { to: '/admin/users', icon: Users, label: 'Users' },
    { to: '/admin/reviews', icon: Star, label: 'Reviews' },
    { to: '/admin/banners', icon: Image, label: 'Banners' },
    { to: '/admin/coupons', icon: Ticket, label: 'Coupons' },
    { to: '/admin/settings', icon: Settings, label: 'Settings' },
];

export default function AdminLayout() {
    const navigate = useNavigate();
    return (
        <div className="admin-layout">
            <a href="#admin-content" className="skip-link">Skip to content</a>
            <aside className="admin-sidebar">
                <div className="admin-sidebar-brand">
                    <span className="navbar-logo" style={{ fontSize: 'var(--font-lg)' }}>ShopVault</span>
                    <span style={{ display: 'block', fontSize: 'var(--font-xs)', color: 'var(--text-muted)', marginTop: 4 }}>Admin Dashboard</span>
                </div>
                <nav className="admin-sidebar-nav" aria-label="Admin navigation">
                    {links.map((l) => (
                        <NavLink
                            key={l.to} to={l.to} end={l.end}
                            className={({ isActive }) => `admin-nav-link ${isActive ? 'active' : ''}`}
                        >
                            <l.icon size={18} /> {l.label}
                        </NavLink>
                    ))}
                </nav>
                <div style={{ padding: '16px 24px', borderTop: '1px solid var(--border)' }}>
                    <button className="btn btn-ghost w-full" style={{ justifyContent: 'flex-start' }} onClick={() => navigate('/')}>
                        <ChevronLeft size={16} /> Back to Store
                    </button>
                </div>
            </aside>
            <main id="admin-content" className="admin-content" tabIndex={-1}>
                <Outlet />
            </main>
        </div>
    );
}
