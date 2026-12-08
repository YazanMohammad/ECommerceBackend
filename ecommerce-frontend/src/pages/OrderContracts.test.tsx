import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { beforeEach, expect, it, vi } from 'vitest';
import { ordersApi } from '../api/orders';
import { dashboardApi } from '../api/dashboard';
import AdminOrders from './admin/AdminOrders';
import Orders from './account/Orders';
import OrderDetail from './account/OrderDetail';
import Dashboard from './admin/Dashboard';
import { OrderStatus, PaymentMethod, PaymentStatus } from '../types';

vi.mock('../api/orders', () => ({ ordersApi: { getAll: vi.fn(), getById: vi.fn(), updateStatus: vi.fn() } }));
vi.mock('../api/dashboard', () => ({ dashboardApi: { getStats: vi.fn(), getRevenueChart: vi.fn(), getTopProducts: vi.fn(), getOrdersByStatus: vi.fn(), getRecentOrders: vi.fn() } }));
// Chart sizing is not available in jsdom; retain mapped pie data for assertions.
vi.mock('recharts', () => ({
    ResponsiveContainer: ({ children }: { children: React.ReactNode }) => <div>{children}</div>,
    Pie: ({ data }: { data: { name: string }[] }) => <div aria-label="Status chart">{data.map((d, i) => <span key={i}>{d.name}</span>)}</div>,
    BarChart: () => null, Bar: () => null, XAxis: () => null, YAxis: () => null, Tooltip: () => null,
    PieChart: ({ children }: { children: React.ReactNode }) => <div>{children}</div>, Cell: () => null,
    LineChart: ({ data }: { data: unknown }) => <div aria-label="Revenue chart">{JSON.stringify(data)}</div>, Line: () => null, CartesianGrid: () => null,
}));
const statuses = [OrderStatus.Pending, OrderStatus.Confirmed, OrderStatus.Processing, OrderStatus.Shipped, OrderStatus.Delivered, OrderStatus.Cancelled, OrderStatus.Refunded];
const names = ['Pending', 'Confirmed', 'Processing', 'Shipped', 'Delivered', 'Cancelled', 'Refunded'];
const createdAt = '2026-11-03T12:00:00Z';
const orders = statuses.map((status) => ({ id: status + 1, orderNumber: `QA-${status}`, status, totalAmount: 25, itemCount: 1, customerName: 'QA Customer', createdAt }));
const detail = (status: OrderStatus) => ({ ...orders[status], subTotal: 25, shippingCost: 0, taxAmount: 0, discountAmount: 0, customerEmail: 'qa@example.invalid', items: [], shippingAddress: { id: 1, fullName: 'QA Customer', phone: '000', addressLine1: 'QA address', city: 'QA city', state: 'QA state', postalCode: '000', country: 'QA country', isDefault: true }, payment: { method: PaymentMethod.CashOnDelivery, status: PaymentStatus.Pending, amount: 25 } });
beforeEach(() => {
    vi.clearAllMocks();
    vi.mocked(ordersApi.getAll).mockResolvedValue({ success: true, data: { items: orders, totalCount: 7, page: 1, pageSize: 10, totalPages: 1, hasPrevious: false, hasNext: false } });
    vi.mocked(ordersApi.updateStatus).mockResolvedValue({ success: true });
    vi.mocked(ordersApi.getById).mockResolvedValue({ success: true, data: detail(OrderStatus.Delivered) });
    vi.mocked(dashboardApi.getStats).mockResolvedValue({ success: true });
    vi.mocked(dashboardApi.getRevenueChart).mockResolvedValue({ success: true, data: { labels: ['2026-11-02', '2026-11-03'], values: [25, 50] } });
    vi.mocked(dashboardApi.getTopProducts).mockResolvedValue({ success: true, data: [] });
    vi.mocked(dashboardApi.getOrdersByStatus).mockResolvedValue({ success: true, data: names.map((status) => ({ status, count: 1 })) });
    vi.mocked(dashboardApi.getRecentOrders).mockResolvedValue({ success: true, data: orders.map(({ id: _id, itemCount: _count, status, ...order }) => ({ ...order, status: names[status] })) });
});
function renderDetail() {
    return render(<MemoryRouter initialEntries={['/account/orders/5']}><Routes><Route path="/account/orders/:id" element={<OrderDetail />} /></Routes></MemoryRouter>);
}

it.each([['admin', AdminOrders], ['customer', Orders], ['dashboard', Dashboard]] as const)('uses all seven canonical backend status labels in %s orders', async (_name, Component) => {
    render(<MemoryRouter><Component /></MemoryRouter>);
    await screen.findByText('#QA-0');
    orders.forEach((order, i) => expect(within(screen.getByText(`#${order.orderNumber}`).closest('tr')!).getByText(names[i])).toBeTruthy());
    if (Component === Dashboard) expect(within(screen.getByLabelText('Status chart')).getByText('Confirmed')).toBeTruthy();
});

it('sends Delivered=4 from the admin status selector rather than cancelling the order', async () => {
    render(<AdminOrders />);
    fireEvent.click((await screen.findAllByRole('button', { name: 'Manage' }))[0]);
    const select = screen.getByRole('combobox', { name: 'New Status' });
    expect(within(select).getAllByRole('option').map((o) => o.textContent)).toEqual(names);
    const delivered = within(select).getByRole('option', { name: 'Delivered' }) as HTMLOptionElement;
    fireEvent.change(select, { target: { value: delivered.value } });
    fireEvent.click(screen.getByRole('button', { name: 'Update' }));
    await waitFor(() => expect(ordersApi.updateStatus).toHaveBeenCalledWith(1, { status: OrderStatus.Delivered }));
});

it.each(statuses)('displays status %s with a correct fulfillment timeline', async (status) => {
    vi.mocked(ordersApi.getById).mockResolvedValue({ success: true, data: detail(status) });
    const { container } = renderDetail();
    await screen.findByRole('heading', { name: `Order #QA-${status}` });
    expect(screen.getAllByText(names[status]).length).toBeGreaterThan(0);
    const steps = container.querySelectorAll('.status-step');
    if (status <= OrderStatus.Delivered) {
        expect(steps.length).toBe(5);
        expect(steps[status].classList.contains('current')).toBe(true);
        expect(container.querySelectorAll('.status-step.completed').length).toBe(status);
    } else expect(steps.length).toBe(0);
});

it.each([['admin', AdminOrders], ['customer', Orders]] as const)('displays createdAt from the real order DTO in %s history', async (_name, Component) => {
    render(<MemoryRouter><Component /></MemoryRouter>);
    const row = (await screen.findByText('#QA-0')).closest('tr')!;
    expect(within(row).getByText(new Date(createdAt).toLocaleDateString())).toBeTruthy();
    expect(screen.queryByText('Invalid Date')).toBeNull();
});

it('displays createdAt on the order detail page', async () => {
    renderDetail();
    expect(await screen.findByText(new Date(createdAt).toLocaleDateString('en-US', { year: 'numeric', month: 'long', day: 'numeric' }))).toBeTruthy();
});

it.each([
    [PaymentMethod.CreditCard, 'Credit Card'], [PaymentMethod.DebitCard, 'Debit Card'],
    [PaymentMethod.PayPal, 'PayPal'], [PaymentMethod.BankTransfer, 'Bank Transfer'], [PaymentMethod.CashOnDelivery, 'Cash on Delivery'],
] as const)('reads payment.method=%s from the real payment DTO', async (method, label) => {
    const order = detail(OrderStatus.Delivered);
    order.payment.method = method;
    vi.mocked(ordersApi.getById).mockResolvedValue({ success: true, data: order });
    renderDetail();
    await screen.findByRole('heading', { name: 'Payment' });
    const methodRow = screen.getByText('Method').closest<HTMLElement>('.cart-summary-row')!;
    expect(within(methodRow).getByText(label)).toBeTruthy();
});

it('does not invent a credit card method when no payment is recorded', async () => {
    vi.mocked(ordersApi.getById).mockResolvedValue({ success: true, data: { ...detail(OrderStatus.Delivered), payment: undefined } });
    renderDetail();
    expect(await screen.findByText('Not recorded')).toBeTruthy();
    expect(screen.queryByText('Credit Card')).toBeNull();
});

it('maps the dashboard revenue labels/values DTO without losing amounts or mislabeling days as months', async () => {
    render(<Dashboard />);
    const chart = await screen.findByLabelText('Revenue chart');
    expect(JSON.parse(chart.textContent!)).toEqual([{ period: '2026-11-02', revenue: 25 }, { period: '2026-11-03', revenue: 50 }]);
    expect(dashboardApi.getRevenueChart).toHaveBeenCalledWith(30);
    expect(screen.getByRole('heading', { name: 'Revenue (30 days)' })).toBeTruthy();
});
