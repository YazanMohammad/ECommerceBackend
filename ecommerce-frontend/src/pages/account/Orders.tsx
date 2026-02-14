import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { Package, Eye } from 'lucide-react';
import { ordersApi } from '../../api/orders';
import Pagination from '../../components/Pagination';
import type { OrderDto } from '../../types';

const statusColors: Record<number, string> = {
    0: 'badge-warning', 1: 'badge-info', 2: 'badge-info', 3: 'badge-success', 4: 'badge-danger', 5: 'badge-neutral',
};
const statusLabels: Record<number, string> = {
    0: 'Pending', 1: 'Processing', 2: 'Shipped', 3: 'Delivered', 4: 'Cancelled', 5: 'Refunded',
};

export default function Orders() {
    const [orders, setOrders] = useState<OrderDto[]>([]);
    const [page, setPage] = useState(1);
    const [totalPages, setTotalPages] = useState(1);
    const [loading, setLoading] = useState(true);

    useEffect(() => {
        setLoading(true);
        ordersApi.getAll({ page, pageSize: 10 }).then((res) => {
            setOrders(res.data?.items ?? []);
            setTotalPages(res.data?.totalPages ?? 1);
        }).catch(() => { }).finally(() => setLoading(false));
    }, [page]);

    if (loading) return <div className="loading-page"><div className="spinner" /></div>;

    return (
        <div className="container page fade-in">
            <div className="page-header"><h1>My Orders</h1></div>

            {orders.length === 0 ? (
                <div className="empty-state">
                    <Package size={48} />
                    <h3>No orders yet</h3>
                    <p>Start shopping to see your orders here</p>
                    <Link to="/products" className="btn btn-primary mt-md">Browse Products</Link>
                </div>
            ) : (
                <>
                    <div className="table-container">
                        <table>
                            <thead>
                                <tr>
                                    <th>Order</th><th>Date</th><th>Items</th><th>Total</th><th>Status</th><th></th>
                                </tr>
                            </thead>
                            <tbody>
                                {orders.map((o) => (
                                    <tr key={o.id}>
                                        <td style={{ fontWeight: 600 }}>#{o.orderNumber}</td>
                                        <td>{new Date(o.orderDate).toLocaleDateString()}</td>
                                        <td>{o.itemCount} items</td>
                                        <td style={{ fontWeight: 600, color: 'var(--accent-light)' }}>${o.totalAmount.toFixed(2)}</td>
                                        <td><span className={`badge ${statusColors[o.status] ?? 'badge-neutral'}`}>{statusLabels[o.status] ?? 'Unknown'}</span></td>
                                        <td><Link to={`/account/orders/${o.id}`} className="btn btn-ghost btn-sm"><Eye size={14} /> View</Link></td>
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
