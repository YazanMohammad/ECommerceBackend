import { fireEvent, render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { expect, it, vi } from 'vitest';
import AdminProducts from './admin/AdminProducts';
import AdminCategories from './admin/AdminCategories';
import AdminBanners from './admin/AdminBanners';
import AdminCoupons from './admin/AdminCoupons';
import AdminSettings from './admin/AdminSettings';
import Addresses from './account/Addresses';
import Checkout from './Checkout';

vi.mock('../api/products', () => ({ productsApi: { getAll: vi.fn().mockResolvedValue({ data: { items: [], totalPages: 1 } }) } }));
vi.mock('../api/categories', () => ({ categoriesApi: { getAll: vi.fn().mockResolvedValue({ data: [{ id: 1, name: 'Test category', slug: 'test', productCount: 1 }] }) } }));
vi.mock('../api/banners', () => ({ bannersApi: { getAll: vi.fn().mockResolvedValue({ data: [] }) } }));
vi.mock('../api/coupons', () => ({ couponsApi: { getAll: vi.fn().mockResolvedValue({ success: true, data: { items: [], page: 1, pageSize: 10, totalCount: 0, totalPages: 0, hasPrevious: false, hasNext: false } }) } }));
vi.mock('../api/addresses', () => ({ addressesApi: { getAll: vi.fn().mockResolvedValue({ data: [] }) } }));
vi.mock('../api/settings', () => ({ settingsApi: { getAll: vi.fn().mockResolvedValue({ data: [{ key: 'storeName', value: 'Test store', group: 'General' }] }) } }));
vi.mock('../context/CartContext', () => ({ useCart: () => ({ cart: { items: [{ id: 1, productName: 'Test item', quantity: 1, totalPrice: 25 }], subTotal: 25 }, clearCart: vi.fn() }) }));

it.each([
    ['product', AdminProducts, 'Add Product'], ['category', AdminCategories, 'Add Category'],
    ['banner', AdminBanners, 'Add Banner'], ['coupon', AdminCoupons, 'Add Coupon'],
    ['address', Addresses, 'Add Address'], ['checkout', Checkout, 'Add New Address'],
] as const)('associates every visible %s form label with its control', async (_name, Component, action) => {
    const { baseElement } = render(<MemoryRouter><Component /></MemoryRouter>);
    fireEvent.click(await screen.findByRole('button', { name: action }));
    const controls = baseElement.querySelectorAll<HTMLInputElement | HTMLSelectElement | HTMLTextAreaElement>('.form-group input, .form-group select, .form-group textarea');
    expect(controls.length).toBeGreaterThan(0);
    for (const control of controls) expect(control.labels?.length, control.outerHTML).toBeGreaterThan(0);
});

it('associates dynamic setting labels with their control', async () => {
    render(<AdminSettings />);
    expect((await screen.findByLabelText('Store Name')).getAttribute('value')).toBe('Test store');
});

it('names operational edit and delete controls', async () => {
    render(<AdminCategories />);
    expect(await screen.findByRole('button', { name: 'Edit Test category' })).toBeTruthy();
    expect(screen.getByRole('button', { name: 'Delete Test category' })).toBeTruthy();
});

it('opens a named category dialog and lets Escape dismiss it', async () => {
    render(<AdminCategories />);
    const add = await screen.findByRole('button', { name: 'Add Category' });
    add.focus();
    fireEvent.click(add);
    expect(screen.getByRole('dialog', { name: 'New Category' })).toBeTruthy();
    fireEvent.keyDown(document.activeElement!, { key: 'Escape' });
    expect(screen.queryByRole('dialog')).toBeNull();
    expect(document.activeElement).toBe(add);
});
