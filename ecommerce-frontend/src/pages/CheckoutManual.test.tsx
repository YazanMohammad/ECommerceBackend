import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { expect, it, vi } from 'vitest';
import Checkout from './Checkout';
import { ordersApi } from '../api/orders';
import { PaymentMethod, type AddressDto, type CartDto } from '../types';

const address: AddressDto = { id: 8, fullName: 'QA Customer', phone: '000', addressLine1: 'QA address', city: 'QA city', state: 'QA state', postalCode: '000', country: 'QA country', isDefault: true };
const cart: CartDto = { id: 1, itemCount: 1, subTotal: 25, items: [{ id: 1, productId: 1, productName: 'QA item', productPrice: 25, quantity: 1, totalPrice: 25 }] };
const clearCart = vi.fn().mockResolvedValue(undefined);
vi.mock('../api/addresses', () => ({ addressesApi: { getAll: vi.fn(async () => ({ success: true, data: [address] })) } }));
vi.mock('../api/orders', () => ({ ordersApi: { create: vi.fn(async () => ({ success: true })) } }));
vi.mock('../context/CartContext', () => ({ useCart: () => ({ cart, isLoading: false, clearCart }) }));
function renderCheckout() {
    render(<MemoryRouter initialEntries={['/checkout']}><Routes><Route path="/checkout" element={<Checkout />} /><Route path="/account/orders" element={<h1>Order history</h1>} /></Routes></MemoryRouter>);
}

it('clearly describes demo/manual checkout and offers only cash on delivery', async () => {
    renderCheckout();
    await screen.findByRole('button', { name: /QA Customer/ });
    expect(screen.getByRole('heading', { name: 'Demo / manual checkout' })).toBeTruthy();
    expect(screen.getByText(/No payment is collected online/)).toBeTruthy();
    const radios = screen.getAllByRole('radio');
    expect(radios.length).toBe(1);
    expect((screen.getByRole('radio', { name: 'Cash on Delivery (manual)' }) as HTMLInputElement).checked).toBe(true);
    expect(screen.queryByRole('radio', { name: /credit|debit|paypal|bank/i })).toBeNull();
    expect(screen.getByRole('button', { name: 'Place Demo Order' })).toBeTruthy();
});

it('submits only the shared CashOnDelivery enum and records an order without charging', async () => {
    renderCheckout();
    await screen.findByRole('button', { name: /QA Customer/ });
    fireEvent.click(screen.getByRole('button', { name: /Place.*Order/ }));
    await waitFor(() => expect(ordersApi.create).toHaveBeenCalledWith({ shippingAddressId: 8, paymentMethod: PaymentMethod.CashOnDelivery, couponCode: undefined, notes: undefined }));
    expect(clearCart).toHaveBeenCalled();
    expect(await screen.findByRole('heading', { name: 'Order history' })).toBeTruthy();
});
