import { useEffect, useState } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { ChevronLeft, Package as PackageIcon } from 'lucide-react';
import { ordersApi } from '../../api/orders';
import type { OrderDetailDto } from '../../types';

const statusLabels: Record<number, string> = { 0: 'Pending', 1: 'Processing', 2: 'Shipped', 3: 'Delivered', 4: 'Cancelled', 5: 'Refunded' };
const paymentLabels: Record<number, string> = { 0: 'Credit Card', 1: 'Debit Card', 2: 'PayPal', 3: 'Bank Transfer', 4: 'Cash on Delivery' };

export default function OrderDetail() {
    const { id } = useParams<{ id: string }>();
    const navigate = useNavigate();
    const [order, setOrder] = useState<OrderDetailDto | null>(null);
    const [loading, setLoading] = useState(true);

    useEffect(() => {
        if (!id) return;
        ordersApi.getById(parseInt(id)).then((res) => setOrder(res.data ?? null))
            .catch(() => navigate('/account/orders'))
            .finally(() => setLoading(false));
    }, [id, navigate]);

    if (loading) return <div className="loading-page"><div className="spinner" /></div>;
    if (!order) return <div className="empty-state"><h3>Order not found</h3></div>;

    const steps = ['Pending', 'Processing', 'Shipped', 'Delivered'];
    const currentStep = order.status <= 3 ? order.status : 0;

    return (
        <div className="container page fade-in">
            <button onClick={() => navigate(-1)} className="btn btn-ghost mb-lg"><ChevronLeft size={18} /> Back</button>
            <div className="page-header flex-between">
                <div>
                    <h1>Order #{order.orderNumber}</h1>
                    <p>{new Date(order.orderDate).toLocaleDateString('en-US', { year: 'numeric', month: 'long', day: 'numeric' })}</p>
                </div>
                <span className="badge badge-info" style={{ fontSize: 'var(--font-sm)', padding: '8px 16px' }}>
                    {statusLabels[order.status]}
                </span>
            </div>

            {/* Timeline */}
            {order.status <= 3 && (
                <div className="card mb-lg">
                    <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: 8, fontSize: 'var(--font-xs)', color: 'var(--text-muted)' }}>
                        {steps.map((s) => <span key={s}>{s}</span>)}
                    </div>
                    <div className="status-timeline">
                        {steps.map((_, i) => (
                            <div key={i} className={`status-step ${i < currentStep ? 'completed' : i === currentStep ? 'current' : ''}`} />
                        ))}
                    </div>
                </div>
            )}

            <div style={{ display: 'grid', gridTemplateColumns: '1fr 400px', gap: 32 }}>
                {/* Items */}
                <div>
                    <div className="card" style={{ padding: 0 }}>
                        <h3 style={{ padding: '16px 20px', fontWeight: 600, borderBottom: '1px solid var(--border)' }}>Items</h3>
                        {order.items.map((item) => (
                            <div key={item.id} className="cart-item">
                                <div className="cart-item-image">
                                    {item.productImageUrl ? (
                                        <img src={item.productImageUrl} alt={item.productName} />
                                    ) : (
                                        <div className="placeholder-image" style={{ width: '100%', height: '100%' }}><PackageIcon size={20} /></div>
                                    )}
                                </div>
                                <div className="cart-item-info">
                                    <div className="cart-item-name">{item.productName}</div>
                                    {item.variantName && <div className="cart-item-variant">{item.variantName}</div>}
                                    <div style={{ fontSize: 'var(--font-xs)', color: 'var(--text-muted)' }}>Qty: {item.quantity}</div>
                                </div>
                                <div className="cart-item-price">${item.totalPrice.toFixed(2)}</div>
                            </div>
                        ))}
                    </div>
                </div>

                {/* Summary */}
                <div>
                    <div className="card mb-lg">
                        <h3 style={{ fontWeight: 600, marginBottom: 12 }}>Payment</h3>
                        <div className="cart-summary-row"><span>Method</span><span>{paymentLabels[order.payment?.paymentMethod ?? 0]}</span></div>
                        <div className="cart-summary-row"><span>Subtotal</span><span>${order.subTotal.toFixed(2)}</span></div>
                        {order.discountAmount > 0 && (
                            <div className="cart-summary-row"><span>Discount</span><span style={{ color: 'var(--success)' }}>-${order.discountAmount.toFixed(2)}</span></div>
                        )}
                        <div className="cart-summary-total"><span>Total</span><span style={{ color: 'var(--accent-light)' }}>${order.totalAmount.toFixed(2)}</span></div>
                    </div>

                    {order.shippingAddress && (
                        <div className="card">
                            <h3 style={{ fontWeight: 600, marginBottom: 12 }}>Shipping Address</h3>
                            <p style={{ fontSize: 'var(--font-sm)', color: 'var(--text-secondary)', lineHeight: 1.6 }}>
                                {order.shippingAddress.fullName}<br />
                                {order.shippingAddress.addressLine1}<br />
                                {order.shippingAddress.city}, {order.shippingAddress.state} {order.shippingAddress.postalCode}<br />
                                {order.shippingAddress.phone}
                            </p>
                        </div>
                    )}
                </div>
            </div>
        </div>
    );
}
