import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { beforeEach, expect, it, vi } from 'vitest';
import client from '../../api/client';
import AdminCoupons from './AdminCoupons';
import { DiscountType, type CouponDto, type PagedResult } from '../../types';

vi.mock('../../api/client', () => ({ default: { get: vi.fn(), post: vi.fn(), put: vi.fn() } }));
const coupon: CouponDto = {
    id: 7, code: 'SAVE', discountType: DiscountType.Percentage, discountValue: 10,
    maximumDiscountAmount: 12, startDate: '2026-11-01T00:00:00Z', endDate: '2026-12-01T00:00:00Z',
    timesUsed: 1, isActive: true,
};
const page: PagedResult<CouponDto> = { items: [coupon], page: 1, pageSize: 10, totalPages: 1, totalCount: 1, hasPrevious: false, hasNext: false };
beforeEach(() => {
    vi.clearAllMocks();
    vi.mocked(client.get).mockResolvedValue({ data: { success: true, data: page } });
});

it('represents free-shipping coupons with the backend enum and preserves their editable type', async () => {
    const shipping = { ...coupon, code: 'SHIP', discountType: DiscountType.FreeShipping, discountValue: 0 };
    vi.mocked(client.get).mockResolvedValue({ data: { success: true, data: { ...page, items: [shipping] } } });
    render(<AdminCoupons />);
    const edit = await screen.findByRole('button', { name: 'Edit SHIP' });
    expect(screen.queryByText('Free shipping', { selector: 'td' })).toBeTruthy();
    fireEvent.click(edit);
    expect(screen.getByRole('option', { name: 'Free shipping' })).toBeTruthy();
    expect((screen.getByLabelText('Discount Type') as HTMLSelectElement).value).toBe(String(DiscountType.FreeShipping));
});

it('renders coupon items from the real paginated API envelope', async () => {
    render(<AdminCoupons />);
    expect(await screen.findByRole('button', { name: 'Edit SAVE' })).toBeTruthy();
    expect(client.get).toHaveBeenCalledWith('/coupons', { params: undefined });
});

it.each(['create', 'update'] as const)('sends the canonical maximum discount and UTC dates on %s', async (action) => {
    vi.mocked(client.post).mockResolvedValue({ data: { success: true, data: coupon } });
    vi.mocked(client.put).mockResolvedValue({ data: { success: true, data: coupon } });
    render(<AdminCoupons />);
    await screen.findByRole('button', { name: 'Edit SAVE' });
    fireEvent.click(screen.getByRole('button', { name: action === 'create' ? 'Add Coupon' : 'Edit SAVE' }));
    if (action === 'update') expect((screen.getByLabelText('Max Discount') as HTMLInputElement).value).toBe('12');
    fireEvent.change(screen.getByLabelText('Code'), { target: { value: 'SAVE' } });
    fireEvent.change(screen.getByLabelText('Max Discount'), { target: { value: '15' } });
    fireEvent.change(screen.getByLabelText('Start Date (UTC)'), { target: { value: '2026-11-03' } });
    fireEvent.change(screen.getByLabelText('End Date (UTC)'), { target: { value: '2026-12-03' } });
    fireEvent.click(screen.getByRole('button', { name: action === 'create' ? 'Create' : 'Update' }));
    const request = action === 'create' ? vi.mocked(client.post) : vi.mocked(client.put);
    await waitFor(() => expect(request).toHaveBeenCalled());
    const [url, payload] = request.mock.calls[0];
    expect(url).toBe(action === 'create' ? '/coupons' : '/coupons/7');
    expect(payload).toMatchObject({ maximumDiscountAmount: 15, startDate: '2026-11-03T00:00:00.000Z', endDate: '2026-12-03T00:00:00.000Z' });
    expect(payload).not.toHaveProperty('maximumDiscount');
});

it('preserves existing UTC coupon instants when editing only the discount', async () => {
    const existing = { ...coupon, startDate: '2026-11-01T14:30:00Z', endDate: '2026-12-01T19:45:00Z' };
    vi.mocked(client.get).mockResolvedValue({ data: { success: true, data: { ...page, items: [existing] } } });
    vi.mocked(client.put).mockResolvedValue({ data: { success: true, data: existing } });
    render(<AdminCoupons />);
    fireEvent.click(await screen.findByRole('button', { name: 'Edit SAVE' }));
    fireEvent.change(screen.getByLabelText('Max Discount'), { target: { value: '15' } });
    fireEvent.click(screen.getByRole('button', { name: 'Update' }));
    await waitFor(() => expect(client.put).toHaveBeenCalledWith('/coupons/7', expect.objectContaining({ maximumDiscountAmount: 15, startDate: '2026-11-01T14:30:00.000Z', endDate: '2026-12-01T19:45:00.000Z' })));
});
