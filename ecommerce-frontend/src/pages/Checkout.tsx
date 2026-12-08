import { useEffect, useState } from 'react';
import { Link, Navigate, useNavigate } from 'react-router-dom';
import { Plus, Banknote } from 'lucide-react';
import toast from 'react-hot-toast';
import { addressesApi } from '../api/addresses';
import { ordersApi } from '../api/orders';
import { couponsApi } from '../api/coupons';
import { useCart } from '../context/CartContext';
import type { AddressDto, CreateAddressDto } from '../types';
import { PaymentMethod } from '../types';

export default function Checkout() {
    const navigate = useNavigate();
    const { cart, clearCart, isLoading } = useCart();
    const [addresses, setAddresses] = useState<AddressDto[]>([]);
    const [selectedAddress, setSelectedAddress] = useState<number | null>(null);

    const [couponCode, setCouponCode] = useState('');
    const [discount, setDiscount] = useState(0);
    const [notes, setNotes] = useState('');
    const [placing, setPlacing] = useState(false);
    const [showNewAddress, setShowNewAddress] = useState(false);
    const [newAddress, setNewAddress] = useState<CreateAddressDto>({
        fullName: '', phone: '', addressLine1: '', city: '', state: '', postalCode: '', country: '', isDefault: false,
    });

    useEffect(() => {
        addressesApi.getAll().then((res) => {
            const list = res.data ?? [];
            setAddresses(list);
            const def = list.find((a) => a.isDefault);
            if (def) setSelectedAddress(def.id);
            else if (list.length > 0) setSelectedAddress(list[0].id);
        }).catch(() => { });
    }, []);

    const validateCoupon = async () => {
        if (!couponCode.trim()) return;
        try {
            const res = await couponsApi.validate({ code: couponCode, orderTotal: cart?.subTotal ?? 0 });
            if (res.data?.isValid) {
                setDiscount(res.data.discountAmount);
                toast.success(`Coupon applied! -$${res.data.discountAmount.toFixed(2)}`);
            } else {
                toast.error(res.data?.message || 'Invalid coupon');
            }
        } catch { toast.error('Could not validate coupon'); }
    };

    const saveNewAddress = async () => {
        try {
            const res = await addressesApi.create(newAddress);
            if (res.data) {
                setAddresses([...addresses, res.data]);
                setSelectedAddress(res.data.id);
                setShowNewAddress(false);
                toast.success('Address saved');
            }
        } catch { toast.error('Failed to save address'); }
    };

    const placeOrder = async () => {
        if (!selectedAddress) { toast.error('Please select a shipping address'); return; }
        setPlacing(true);
        try {
            const res = await ordersApi.create({
                shippingAddressId: selectedAddress,
                paymentMethod: PaymentMethod.CashOnDelivery,
                couponCode: couponCode || undefined,
                notes: notes || undefined,
            });
            if (res.success) {
                await clearCart();
                toast.success('Demo order recorded. No online payment collected.');
                navigate('/account/orders');
            }
        } catch { toast.error('Failed to place order'); }
        finally { setPlacing(false); }
    };

    if (isLoading) return <div className="loading-page" role="status" aria-label="Loading checkout"><div className="spinner" /></div>;
    if (!cart) return <div className="container page empty-state"><h1>Checkout</h1><p>Your cart is not available yet.</p><Link to="/cart" className="btn btn-secondary mt-lg">Return to cart</Link></div>;
    if (cart.items.length === 0) return <Navigate to="/cart" replace />;

    const total = cart.subTotal - discount;

    return (
        <div className="container page fade-in">
            <div className="page-header"><h1>Checkout</h1></div>

            <div className="checkout-layout">
                <div>
                    {/* Shipping Address */}
                    <div className="card mb-lg">
                        <h3 style={{ fontWeight: 600, marginBottom: 16 }}>Shipping Address</h3>
                        <div className="grid grid-2" style={{ marginBottom: 16 }}>
                            {addresses.map((addr) => (
                                <button type="button" aria-pressed={selectedAddress === addr.id}
                                    key={addr.id}
                                    className={`address-card ${selectedAddress === addr.id ? 'selected' : ''}`}
                                    onClick={() => setSelectedAddress(addr.id)}
                                >
                                    <span className="address-card-name">{addr.fullName}</span>
                                    <span className="address-card-detail">{addr.addressLine1}</span>
                                    <span className="address-card-detail">{addr.city}, {addr.state} {addr.postalCode}</span>
                                    <span className="address-card-detail">{addr.phone}</span>
                                </button>
                            ))}
                        </div>
                        <button className="btn btn-secondary btn-sm" onClick={() => setShowNewAddress(!showNewAddress)}>
                            <Plus size={14} /> Add New Address
                        </button>

                        {showNewAddress && (
                            <div style={{ marginTop: 16 }}>
                                <div className="form-row mb-md">
                                    <div className="form-group">
                                        <label className="form-label" htmlFor="checkout-full-name">Full Name</label>
                                        <input id="checkout-full-name" className="form-input" value={newAddress.fullName} onChange={(e) => setNewAddress({ ...newAddress, fullName: e.target.value })} />
                                    </div>
                                    <div className="form-group">
                                        <label className="form-label" htmlFor="checkout-phone">Phone</label>
                                        <input id="checkout-phone" className="form-input" value={newAddress.phone} onChange={(e) => setNewAddress({ ...newAddress, phone: e.target.value })} />
                                    </div>
                                </div>
                                <div className="form-group mb-md">
                                    <label className="form-label" htmlFor="checkout-address">Address</label>
                                    <input id="checkout-address" className="form-input" value={newAddress.addressLine1} onChange={(e) => setNewAddress({ ...newAddress, addressLine1: e.target.value })} />
                                </div>
                                <div className="form-row mb-md">
                                    <div className="form-group">
                                        <label className="form-label" htmlFor="checkout-city">City</label>
                                        <input id="checkout-city" className="form-input" value={newAddress.city} onChange={(e) => setNewAddress({ ...newAddress, city: e.target.value })} />
                                    </div>
                                    <div className="form-group">
                                        <label className="form-label" htmlFor="checkout-state">State</label>
                                        <input id="checkout-state" className="form-input" value={newAddress.state} onChange={(e) => setNewAddress({ ...newAddress, state: e.target.value })} />
                                    </div>
                                </div>
                                <div className="form-row mb-md">
                                    <div className="form-group">
                                        <label className="form-label" htmlFor="checkout-postal-code">Postal Code</label>
                                        <input id="checkout-postal-code" className="form-input" value={newAddress.postalCode} onChange={(e) => setNewAddress({ ...newAddress, postalCode: e.target.value })} />
                                    </div>
                                    <div className="form-group">
                                        <label className="form-label" htmlFor="checkout-country">Country</label>
                                        <input id="checkout-country" className="form-input" value={newAddress.country} onChange={(e) => setNewAddress({ ...newAddress, country: e.target.value })} />
                                    </div>
                                </div>
                                <button className="btn btn-primary btn-sm" onClick={saveNewAddress}>Save Address</button>
                            </div>
                        )}
                    </div>

                    {/* Payment */}
                    <div className="card mb-lg">
                        <h3 style={{ fontWeight: 600, marginBottom: 16 }}>Demo / manual checkout</h3>
                        <p id="checkout-payment-notice" style={{ fontSize: 'var(--font-sm)', color: 'var(--text-secondary)', marginBottom: 16 }}>
                            This demo records an order for manual handling. No payment is collected online; cards and PayPal are not charged.
                        </p>
                        <label style={{ display: 'flex', alignItems: 'center', gap: 8, padding: '8px 0' }}>
                            <input type="radio" name="payment" value={PaymentMethod.CashOnDelivery} checked readOnly aria-describedby="checkout-payment-notice" />
                            <Banknote size={16} />
                            <span style={{ fontSize: 'var(--font-sm)' }}>Cash on Delivery (manual)</span>
                        </label>
                    </div>

                    {/* Notes */}
                    <div className="card">
                        <h3 style={{ fontWeight: 600, marginBottom: 16 }}>Order Notes (Optional)</h3>
                        <textarea aria-label="Order notes (optional)" className="form-input w-full" rows={3} value={notes} onChange={(e) => setNotes(e.target.value)} placeholder="Special instructions..." />
                    </div>
                </div>

                {/* Summary */}
                <div>
                    <div className="cart-summary">
                        <h3 style={{ fontWeight: 700, marginBottom: 16 }}>Order Summary</h3>
                        {cart.items.map((item) => (
                            <div key={item.id} className="cart-summary-row">
                                <span>{item.productName} × {item.quantity}</span>
                                <span>${item.totalPrice.toFixed(2)}</span>
                            </div>
                        ))}
                        <div className="divider" />
                        <div className="cart-summary-row"><span>Subtotal</span><span>${cart.subTotal.toFixed(2)}</span></div>
                        {discount > 0 && (
                            <div className="cart-summary-row"><span>Discount</span><span style={{ color: 'var(--success)' }}>-${discount.toFixed(2)}</span></div>
                        )}
                        <div className="cart-summary-total">
                            <span>Total</span><span style={{ color: 'var(--accent-light)' }}>${total.toFixed(2)}</span>
                        </div>

                        <div style={{ display: 'flex', gap: 8, marginTop: 16 }}>
                            <input aria-label="Coupon code" className="form-input" style={{ flex: 1 }} placeholder="Coupon code" value={couponCode} onChange={(e) => setCouponCode(e.target.value)} />
                            <button className="btn btn-secondary btn-sm" onClick={validateCoupon}>Apply</button>
                        </div>

                        <button className="btn btn-primary btn-lg w-full mt-lg" onClick={placeOrder} disabled={placing}>
                            {placing ? 'Recording Demo Order...' : 'Place Demo Order'}
                        </button>
                    </div>
                </div>
            </div>
        </div>
    );
}
