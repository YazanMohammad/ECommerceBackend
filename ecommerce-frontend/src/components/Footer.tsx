import { Link } from 'react-router-dom';

export default function Footer() {
    return (
        <footer className="footer">
            <div className="container">
                <div className="footer-grid">
                    <div className="footer-brand">
                        <Link to="/" className="navbar-logo">ShopVault</Link>
                        <p>Your premium destination for quality products. We bring you the finest selection with unbeatable prices and exceptional service.</p>
                    </div>
                    <div className="footer-col">
                        <h4>Shop</h4>
                        <Link to="/products">All Products</Link>
                        <Link to="/products?isFeatured=true">Featured</Link>
                        <Link to="/products?sortBy=createdAt&sortDescending=true">New Arrivals</Link>
                    </div>
                    <div className="footer-col">
                        <h4>Account</h4>
                        <Link to="/login">Sign In</Link>
                        <Link to="/register">Register</Link>
                        <Link to="/account/orders">My Orders</Link>
                        <Link to="/account/addresses">Addresses</Link>
                    </div>
                    <div className="footer-col">
                        <h4>Support</h4>
                        <a href="#">Contact Us</a>
                        <a href="#">FAQ</a>
                        <a href="#">Shipping Info</a>
                        <a href="#">Returns</a>
                    </div>
                </div>
                <div className="footer-bottom">
                    <p>© {new Date().getFullYear()} ShopVault. All rights reserved.</p>
                </div>
            </div>
        </footer>
    );
}
