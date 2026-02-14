import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Plus, CreditCard } from 'lucide-react';
import toast from 'react-hot-toast';
import { addressesApi } from '../api/addresses';
import { ordersApi } from '../api/orders';
import { couponsApi } from '../api/coupons';
import { useCart } from '../context/CartContext';
import type { AddressDto, CreateAddressDto, PaymentMethod } from '../types';

export default function Checkout() {
    const navigate = useNavigate();
    const { cart, clearCart } = useCart();
    const [addresses, setAddresses] = useState<AddressDto[]>([]);
    const [selectedAddress, setSelectedAddress] = useState<number | null>(null);
    const [paymentMethod, setPaymentMethod] = useState<PaymentMethod>(0);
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
                paymentMethod,
                couponCode: couponCode || undefined,
                notes: notes || undefined,
            });
            if (res.success) {
                await clearCart();
                toast.success('Order placed successfully!');
                navigate('/account/orders');
            }
        } catch { toast.error('Failed to place order'); }
        finally { setPlacing(false); }
    };

    if (!cart || cart.items.length === 0) {
        navigate('/cart');
        return null;
    }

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
                                <div
                                    key={addr.id}
                                    className={`address-card ${selectedAddress === addr.id ? 'selected' : ''}`}
                                    onClick={() => setSelectedAddress(addr.id)}
                                >
                                    <div className="address-card-name">{addr.fullName}</div>
                                    <div className="address-card-detail">{addr.addressLine1}</div>
                                    <div className="address-card-detail">{addr.city}, {addr.state} {addr.postalCode}</div>
                                    <div className="address-card-detail">{addr.phone}</div>
                                </div>
                            ))}
                        </div>
                        <button className="btn btn-secondary btn-sm" onClick={() => setShowNewAddress(!showNewAddress)}>
                            <Plus size={14} /> Add New Address
                        </button>

                        {showNewAddress && (
                            <div style={{ marginTop: 16 }}>
                                <div className="form-row mb-md">
                                    <div className="form-group">
                                        <label className="form-label">Full Name</label>
                                        <input className="form-input" value={newAddress.fullName} onChange={(e) => setNewAddress({ ...newAddress, fullName: e.target.value })} />
                                    </div>
                                    <div className="form-group">
                                        <label className="form-label">Phone</label>
                                        <input className="form-input" value={newAddress.phone} onChange={(e) => setNewAddress({ ...newAddress, phone: e.target.value })} />
                                    </div>
                                </div>
                                <div className="form-group mb-md">
                                    <label className="form-label">Address</label>
                                    <input className="form-input" value={newAddress.addressLine1} onChange={(e) => setNewAddress({ ...newAddress, addressLine1: e.target.value })} />
                                </div>
                                <div className="form-row mb-md">
                                    <div className="form-group">
                                        <label className="form-label">City</label>
                                        <input className="form-input" value={newAddress.city} onChange={(e) => setNewAddress({ ...newAddress, city: e.target.value })} />
                                    </div>
                                    <div className="form-group">
                                        <label className="form-label">State</label>
                                        <input className="form-input" value={newAddress.state} onChange={(e) => setNewAddress({ ...newAddress, state: e.target.value })} />
                                    </div>
                                </div>
                                <div className="form-row mb-md">
                                    <div className="form-group">
                                        <label className="form-label">Postal Code</label>
                                        <input className="form-input" value={newAddress.postalCode} onChange={(e) => setNewAddress({ ...newAddress, postalCode: e.target.value })} />
                                    </div>
                                    <div className="form-group">
                                        <label className="form-label">Country</label>
                                        <input className="form-input" value={newAddress.country} onChange={(e) => setNewAddress({ ...newAddress, country: e.target.value })} />
                                    </div>
                                </div>
                                <button className="btn btn-primary btn-sm" onClick={saveNewAddress}>Save Address</button>
                            </div>
                        )}
                    </div>

                    {/* Payment */}
                    <div className="card mb-lg">
                        <h3 style={{ fontWeight: 600, marginBottom: 16 }}>Payment Method</h3>
                        {([
                            [0, 'Credit Card'], [1, 'Debit Card'], [2, 'PayPal'], [3, 'Bank Transfer'], [4, 'Cash on Delivery'],
                        ] as [number, string][]).map(([val, label]) => (
                            <label key={val} style={{ display: 'flex', alignItems: 'center', gap: 8, padding: '8px 0', cursor: 'pointer' }}>
                                <input type="radio" name="payment" checked={paymentMethod === val} onChange={() => setPaymentMethod(val as PaymentMethod)} />
                                <CreditCard size={16} />
                                <span style={{ fontSize: 'var(--font-sm)' }}>{label}</span>
                            </label>
                        ))}
                    </div>

                    {/* Notes */}
                    <div className="card">
                        <h3 style={{ fontWeight: 600, marginBottom: 16 }}>Order Notes (Optional)</h3>
                        <textarea className="form-input w-full" rows={3} value={notes} onChange={(e) => setNotes(e.target.value)} placeholder="Special instructions..." />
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
                            <input className="form-input" style={{ flex: 1 }} placeholder="Coupon code" value={couponCode} onChange={(e) => setCouponCode(e.target.value)} />
                            <button className="btn btn-secondary btn-sm" onClick={validateCoupon}>Apply</button>
                        </div>

                        <button className="btn btn-primary btn-lg w-full mt-lg" onClick={placeOrder} disabled={placing}>
                            {placing ? 'Placing Order...' : 'Place Order'}
                        </button>
                    </div>
                </div>
            </div>
        </div>
    );
}
