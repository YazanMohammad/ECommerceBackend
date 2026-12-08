import { useEffect, useState } from 'react';
import { DollarSign, ShoppingCart, Users, Package, TrendingUp } from 'lucide-react';
import { BarChart, Bar, XAxis, YAxis, Tooltip, ResponsiveContainer, PieChart, Pie, Cell, LineChart, Line, CartesianGrid } from 'recharts';
import { dashboardApi } from '../../api/dashboard';
import { OrderStatus, type DashboardStatsDto, type TopProductDto, type OrderStatusCountDto, type RecentOrderDto } from '../../types';

import { orderStatusLabels as statusLabels } from '../../types/orderPresentation';
const COLORS = ['#1d1d1f', '#626269', '#8b8b93', '#b0b0b8', '#d2d2d7', '#e8e8ed'];

export default function Dashboard() {
    const [stats, setStats] = useState<DashboardStatsDto | null>(null);
    const [revenue, setRevenue] = useState<{ period: string; revenue: number }[]>([]);
    const [topProducts, setTopProducts] = useState<TopProductDto[]>([]);
    const [ordersByStatus, setOrdersByStatus] = useState<OrderStatusCountDto[]>([]);
    const [recentOrders, setRecentOrders] = useState<RecentOrderDto[]>([]);
    const [loading, setLoading] = useState(true);

    useEffect(() => {
        Promise.all([
            dashboardApi.getStats(),
            dashboardApi.getRevenueChart(30),
            dashboardApi.getTopProducts(5),
            dashboardApi.getOrdersByStatus(),
            dashboardApi.getRecentOrders(5),
        ]).then(([s, r, tp, os, ro]) => {
            setStats(s.data ?? null);
            setRevenue(r.data?.labels.map((period, i) => ({ period, revenue: r.data!.values[i] })) ?? []);
            setTopProducts(tp.data ?? []);
            setOrdersByStatus(os.data ?? []);
            setRecentOrders(ro.data ?? []);
        }).catch(() => { }).finally(() => setLoading(false));
    }, []);

    if (loading) return <div className="loading-page"><div className="spinner" /></div>;

    const statCards = stats ? [
        { label: 'Total Revenue', value: `$${stats.totalRevenue.toLocaleString()}`, icon: DollarSign, color: '#10b981' },
        { label: 'Total Orders', value: stats.totalOrders.toLocaleString(), icon: ShoppingCart, color: '#3b82f6' },
        { label: 'Total Customers', value: stats.totalCustomers.toLocaleString(), icon: Users, color: '#f59e0b' },
        { label: 'Total Products', value: stats.totalProducts.toLocaleString(), icon: Package, color: '#7c3aed' },
    ] : [];

    return (
        <div className="fade-in">
            <div className="admin-header">
                <h1>Dashboard</h1>
                <span style={{ fontSize: 'var(--font-sm)', color: 'var(--text-muted)' }}>
                    Welcome back! Here's what's happening.
                </span>
            </div>

            {/* Stats */}
            <div className="grid grid-4 mb-lg">
                {statCards.map((s) => (
                    <div key={s.label} className="stat-card">
                        <div className="stat-icon">
                            <s.icon size={22} />
                        </div>
                        <div>
                            <div className="stat-value">{s.value}</div>
                            <div className="stat-label">{s.label}</div>
                        </div>
                    </div>
                ))}
            </div>

            {/* Charts Row */}
            <div className="grid grid-2 mb-lg">
                {/* Revenue Chart */}
                <div className="card">
                    <h3 style={{ fontWeight: 600, marginBottom: 16 }}><TrendingUp size={16} style={{ verticalAlign: 'middle', marginRight: 6 }} />Revenue (30 days)</h3>
                    <ResponsiveContainer width="100%" height={280}>
                        <LineChart data={revenue}>
                            <CartesianGrid stroke="var(--border)" strokeDasharray="3 3" />
                            <XAxis dataKey="period" stroke="var(--text-muted)" fontSize={12} />
                            <YAxis stroke="var(--text-muted)" fontSize={12} />
                            <Tooltip contentStyle={{ background: 'var(--bg-card)', border: '1px solid var(--border)', borderRadius: 8, color: 'var(--text-primary)' }} />
                            <Line type="monotone" dataKey="revenue" stroke="#1d1d1f" strokeWidth={2} dot={{ fill: '#1d1d1f' }} />
                        </LineChart>
                    </ResponsiveContainer>
                </div>

                {/* Orders by Status */}
                <div className="card">
                    <h3 style={{ fontWeight: 600, marginBottom: 16 }}>Orders by Status</h3>
                    <ResponsiveContainer width="100%" height={280}>
                        <PieChart>
                            <Pie data={ordersByStatus.map((o) => ({ ...o, name: statusLabels[OrderStatus[o.status as keyof typeof OrderStatus]] ?? 'Unknown' }))} dataKey="count" nameKey="name"
                                cx="50%" cy="50%" outerRadius={100} label={({ name, percent }) => `${name} ${(percent * 100).toFixed(0)}%`}>
                                {ordersByStatus.map((_, i) => <Cell key={i} fill={COLORS[i % COLORS.length]} />)}
                            </Pie>
                            <Tooltip contentStyle={{ background: 'var(--bg-card)', border: '1px solid var(--border)', borderRadius: 8, color: 'var(--text-primary)' }} />
                        </PieChart>
                    </ResponsiveContainer>
                </div>
            </div>

            <div className="grid grid-2">
                {/* Top Products */}
                <div className="card">
                    <h3 style={{ fontWeight: 600, marginBottom: 16 }}>Top Products</h3>
                    <ResponsiveContainer width="100%" height={250}>
                        <BarChart data={topProducts} layout="vertical">
                            <XAxis type="number" stroke="var(--text-muted)" fontSize={12} />
                            <YAxis dataKey="productName" type="category" width={120} stroke="var(--text-muted)" fontSize={11} />
                            <Tooltip contentStyle={{ background: 'var(--bg-card)', border: '1px solid var(--border)', borderRadius: 8, color: 'var(--text-primary)' }} />
                            <Bar dataKey="totalRevenue" fill="#626269" radius={[0, 4, 4, 0]} />
                        </BarChart>
                    </ResponsiveContainer>
                </div>

                {/* Recent Orders */}
                <div className="card" style={{ padding: 0 }}>
                    <h3 style={{ fontWeight: 600, padding: '20px 20px 12px' }}>Recent Orders</h3>
                    <table>
                        <thead>
                            <tr><th>Order</th><th>Customer</th><th>Total</th><th>Status</th></tr>
                        </thead>
                        <tbody>
                            {recentOrders.map((o) => (
                                <tr key={o.orderNumber}>
                                    <td style={{ fontWeight: 600 }}>#{o.orderNumber}</td>
                                    <td>{o.customerName}</td>
                                    <td style={{ color: 'var(--accent-light)' }}>${o.totalAmount.toFixed(2)}</td>
                                    <td><span className="badge badge-info">{statusLabels[OrderStatus[o.status as keyof typeof OrderStatus]] ?? 'Unknown'}</span></td>
                                </tr>
                            ))}
                        </tbody>
                    </table>
                </div>
            </div>
        </div>
    );
}
