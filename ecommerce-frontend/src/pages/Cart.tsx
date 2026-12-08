import { Link, useNavigate } from 'react-router-dom';
import { Trash2, ShoppingBag, Package } from 'lucide-react';
import { useCart } from '../context/CartContext';
import { useAuth } from '../context/AuthContext';
import toast from 'react-hot-toast';

export default function Cart() {
    const { cart, updateItem, removeItem, clearCart, isLoading } = useCart();
    const { user } = useAuth();
    const navigate = useNavigate();

    if (!user) {
        return (
            <div className="container page">
                <div className="empty-state">
                    <ShoppingBag size={48} />
                    <h3>Sign in to view your cart</h3>
                    <Link to="/login" className="btn btn-primary mt-md">Sign In</Link>
                </div>
            </div>
        );
    }

    if (isLoading) return <div className="loading-page"><div className="spinner" /></div>;

    if (!cart || cart.items.length === 0) {
        return (
            <div className="container page">
                <div className="empty-state">
                    <ShoppingBag size={48} />
                    <h3>Your cart is empty</h3>
                    <p>Discover products you'll love</p>
                    <Link to="/products" className="btn btn-primary mt-md">Browse Products</Link>
                </div>
            </div>
        );
    }

    return (
        <div className="container page fade-in">
            <div className="page-header flex-between">
                <h1>Shopping Cart ({cart.itemCount} items)</h1>
                <button className="btn btn-ghost" onClick={() => { clearCart(); toast.success('Cart cleared'); }}>
                    Clear Cart
                </button>
            </div>

            <div className="cart-layout">
                {/* Cart Items */}
                <div className="card" style={{ padding: 0 }}>
                    {cart.items.map((item) => (
                        <div key={item.id} className="cart-item">
                            <div className="cart-item-image">
                                {item.productImageUrl ? (
                                    <img src={item.productImageUrl} alt={item.productName} />
                                ) : (
                                    <div className="placeholder-image" style={{ width: '100%', height: '100%' }}>
                                        <Package size={24} />
                                    </div>
                                )}
                            </div>
                            <div className="cart-item-info">
                                <div className="cart-item-name">{item.productName}</div>
                                {item.variantName && <div className="cart-item-variant">{item.variantName}</div>}
                                <div style={{ fontSize: 'var(--font-sm)', color: 'var(--text-muted)', marginTop: 4 }}>
                                    ${item.productPrice.toFixed(2)} each
                                </div>
                            </div>
                            <div className="quantity-selector">
                                <button aria-label={`Decrease quantity for ${item.productName}`} onClick={() => updateItem(item.id, Math.max(1, item.quantity - 1))}>−</button>
                                <span>{item.quantity}</span>
                                <button aria-label={`Increase quantity for ${item.productName}`} onClick={() => updateItem(item.id, item.quantity + 1)}>+</button>
                            </div>
                            <div className="cart-item-price">${item.totalPrice.toFixed(2)}</div>
                            <button aria-label={`Remove ${item.productName}`} className="btn btn-ghost" onClick={() => { removeItem(item.id); toast.success('Removed'); }}>
                                <Trash2 size={16} color="var(--danger)" />
                            </button>
                        </div>
                    ))}
                </div>

                {/* Summary */}
                <div className="cart-summary">
                    <h3 style={{ fontWeight: 700, marginBottom: 16 }}>Order Summary</h3>
                    <div className="cart-summary-row">
                        <span>Subtotal</span><span>${cart.subTotal.toFixed(2)}</span>
                    </div>
                    <div className="cart-summary-row">
                        <span>Shipping</span><span style={{ color: 'var(--success)' }}>Calculated at checkout</span>
                    </div>
                    <div className="cart-summary-total">
                        <span>Total</span><span style={{ color: 'var(--accent-light)' }}>${cart.subTotal.toFixed(2)}</span>
                    </div>
                    <button
                        className="btn btn-primary btn-lg w-full mt-lg"
                        onClick={() => navigate('/checkout')}
                    >Proceed to Checkout</button>
                    <Link to="/products" className="btn btn-secondary w-full mt-sm" style={{ justifyContent: 'center' }}>
                        Continue Shopping
                    </Link>
                </div>
            </div>
        </div>
    );
}
