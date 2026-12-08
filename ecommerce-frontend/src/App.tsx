import { BrowserRouter, Routes, Route, Outlet, NavLink, useLocation } from 'react-router-dom';
import { lazy, Suspense } from 'react';
import { Toaster } from 'react-hot-toast';
import { AuthProvider } from './context/AuthContext';
import { CartProvider } from './context/CartContext';
import Navbar from './components/Navbar';
import Footer from './components/Footer';
import ProtectedRoute from './components/ProtectedRoute';

// Pages
import Home from './pages/Home';
import Products from './pages/Products';
import ProductDetail from './pages/ProductDetail';
import Cart from './pages/Cart';
import Checkout from './pages/Checkout';
import Login from './pages/Login';
import Register from './pages/Register';

// Account Pages
import Orders from './pages/account/Orders';
import OrderDetail from './pages/account/OrderDetail';
import Addresses from './pages/account/Addresses';

// Admin Pages
import AdminLayout from './pages/admin/AdminLayout';
const Dashboard = lazy(() => import('./pages/admin/Dashboard'));
import AdminProducts from './pages/admin/AdminProducts';
import AdminOrders from './pages/admin/AdminOrders';
import AdminCategories from './pages/admin/AdminCategories';
import AdminUsers from './pages/admin/AdminUsers';
import AdminReviews from './pages/admin/AdminReviews';
import AdminBanners from './pages/admin/AdminBanners';
import AdminCoupons from './pages/admin/AdminCoupons';
import AdminSettings from './pages/admin/AdminSettings';

export function StorefrontLayout() {
    const { pathname } = useLocation();
    return (
        <>
            <a href="#main-content" className="skip-link">Skip to content</a>
            <Navbar />
            <main id="main-content" tabIndex={-1}>
                {pathname.startsWith('/account/') && (
                    <nav aria-label="Account navigation" className="container account-nav mt-lg">
                        <NavLink to="/account/orders">Orders</NavLink>
                        <NavLink to="/account/addresses">Addresses</NavLink>
                    </nav>
                )}
                <Outlet />
            </main>
            <Footer />
        </>
    );
}

export default function App() {
    return (
        <BrowserRouter>
            <AuthProvider>
                <CartProvider>
                    <Toaster
                        position="top-right"
                        toastOptions={{
                            style: {
                                background: 'var(--bg-card)',
                                color: 'var(--text-primary)',
                                border: '1px solid var(--border)',
                                borderRadius: 'var(--radius-md)',
                            },
                        }}
                    />
                    <Routes>
                        {/* Storefront routes */}
                        <Route element={<StorefrontLayout />}>
                            <Route path="/" element={<Home />} />
                            <Route path="/products" element={<Products />} />
                            <Route path="/products/:slug" element={<ProductDetail />} />
                            <Route path="/cart" element={<Cart />} />
                            <Route path="/login" element={<Login />} />
                            <Route path="/register" element={<Register />} />
                            <Route path="/checkout" element={
                                <ProtectedRoute><Checkout /></ProtectedRoute>
                            } />
                            <Route path="/account/orders" element={
                                <ProtectedRoute><Orders /></ProtectedRoute>
                            } />
                            <Route path="/account/orders/:id" element={
                                <ProtectedRoute><OrderDetail /></ProtectedRoute>
                            } />
                            <Route path="/account/addresses" element={
                                <ProtectedRoute><Addresses /></ProtectedRoute>
                            } />
                        </Route>

                        {/* Admin routes */}
                        <Route path="/admin" element={
                            <ProtectedRoute requireAdmin><AdminLayout /></ProtectedRoute>
                        }>
                            <Route index element={<Suspense fallback={<div className="loading-page" role="status" aria-label="Loading dashboard"><div className="spinner" /></div>}><Dashboard /></Suspense>} />
                            <Route path="products" element={<AdminProducts />} />
                            <Route path="orders" element={<AdminOrders />} />
                            <Route path="categories" element={<AdminCategories />} />
                            <Route path="users" element={<AdminUsers />} />
                            <Route path="reviews" element={<AdminReviews />} />
                            <Route path="banners" element={<AdminBanners />} />
                            <Route path="coupons" element={<AdminCoupons />} />
                            <Route path="settings" element={<AdminSettings />} />
                        </Route>
                    </Routes>
                </CartProvider>
            </AuthProvider>
        </BrowserRouter>
    );
}
