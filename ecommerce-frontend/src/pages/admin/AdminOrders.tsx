import { useEffect, useState } from 'react';
import { Eye } from 'lucide-react';
import toast from 'react-hot-toast';
import { ordersApi } from '../../api/orders';
import Pagination from '../../components/Pagination';
import type { OrderDto } from '../../types';

const statusLabels: Record<number, string> = { 0: 'Pending', 1: 'Processing', 2: 'Shipped', 3: 'Delivered', 4: 'Cancelled', 5: 'Refunded' };
const statusColors: Record<number, string> = { 0: 'badge-warning', 1: 'badge-info', 2: 'badge-info', 3: 'badge-success', 4: 'badge-danger', 5: 'badge-neutral' };

export default function AdminOrders() {
    const [orders, setOrders] = useState<OrderDto[]>([]);
    const [page, setPage] = useState(1);
    const [totalPages, setTotalPages] = useState(1);
    const [loading, setLoading] = useState(true);
    const [selectedOrder, setSelectedOrder] = useState<OrderDto | null>(null);
    const [newStatus, setNewStatus] = useState(0);

    const load = () => {
        setLoading(true);
        ordersApi.getAll({ page, pageSize: 10 }).then((res) => {
            setOrders(res.data?.items ?? []);
            setTotalPages(res.data?.totalPages ?? 1);
        }).catch(() => { }).finally(() => setLoading(false));
    };
    useEffect(load, [page]);

    const updateStatus = async () => {
        if (!selectedOrder) return;
        try {
            await ordersApi.updateStatus(selectedOrder.id, { status: newStatus });
            toast.success('Status updated');
            setSelectedOrder(null);
            load();
        } catch { toast.error('Failed to update'); }
    };

    return (
        <div className="fade-in">
            <div className="admin-header"><h1>Orders</h1></div>

            {selectedOrder && (
                <div className="modal-overlay" onClick={() => setSelectedOrder(null)}>
                    <div className="modal" onClick={(e) => e.stopPropagation()}>
                        <h2>Update Order #{selectedOrder.orderNumber}</h2>
                        <div className="form-group mb-md">
                            <label className="form-label">Current Status</label>
                            <span className={`badge ${statusColors[selectedOrder.status]}`}>{statusLabels[selectedOrder.status]}</span>
                        </div>
                        <div className="form-group mb-md">
                            <label className="form-label">New Status</label>
                            <select className="form-input" value={newStatus} onChange={(e) => setNewStatus(parseInt(e.target.value))}>
                                {Object.entries(statusLabels).map(([k, v]) => <option key={k} value={k}>{v}</option>)}
                            </select>
                        </div>
                        <div className="modal-actions">
                            <button className="btn btn-secondary" onClick={() => setSelectedOrder(null)}>Cancel</button>
                            <button className="btn btn-primary" onClick={updateStatus}>Update</button>
                        </div>
                    </div>
                </div>
            )}

            {loading ? <div className="loading-page"><div className="spinner" /></div> : (
                <>
                    <div className="table-container">
                        <table>
                            <thead><tr><th>Order</th><th>Date</th><th>Customer</th><th>Items</th><th>Total</th><th>Status</th><th></th></tr></thead>
                            <tbody>
                                {orders.map((o) => (
                                    <tr key={o.id}>
                                        <td style={{ fontWeight: 600 }}>#{o.orderNumber}</td>
                                        <td>{new Date(o.orderDate).toLocaleDateString()}</td>
                                        <td>{o.customerName}</td>
                                        <td>{o.itemCount}</td>
                                        <td style={{ color: 'var(--accent-light)', fontWeight: 600 }}>${o.totalAmount.toFixed(2)}</td>
                                        <td><span className={`badge ${statusColors[o.status]}`}>{statusLabels[o.status]}</span></td>
                                        <td>
                                            <button className="btn btn-ghost btn-sm" onClick={() => { setSelectedOrder(o); setNewStatus(o.status); }}>
                                                <Eye size={14} /> Manage
                                            </button>
                                        </td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    </div>
                    <Pagination page={page} totalPages={totalPages} onPageChange={setPage} />
                </>
            )}
        </div>
    );
}
