import { render, screen } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { expect, it, vi } from 'vitest';
import Checkout from './Checkout';
vi.mock('../context/CartContext', () => ({ useCart: () => ({ cart: null, isLoading: true, clearCart: vi.fn() }) }));
vi.mock('../api/addresses', () => ({ addressesApi: { getAll: vi.fn().mockResolvedValue({ data: [] }) } }));

it('waits for cart hydration rather than redirecting during render', () => {
    render(<MemoryRouter initialEntries={['/checkout']}><Routes><Route path="/checkout" element={<Checkout />} /><Route path="/cart" element={<h1>Cart redirect</h1>} /></Routes></MemoryRouter>);
    expect(screen.getByRole('status', { name: 'Loading checkout' })).toBeTruthy();
    expect(screen.queryByText('Cart redirect')).toBeNull();
});
