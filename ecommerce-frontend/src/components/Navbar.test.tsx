import { fireEvent, render, screen } from '@testing-library/react';
import { MemoryRouter, useLocation } from 'react-router-dom';
import { expect, it, vi } from 'vitest';
import Navbar from './Navbar';

vi.mock('../context/AuthContext', () => ({ useAuth: () => ({ user: null, isAdmin: false, logout: vi.fn() }) }));
vi.mock('../context/CartContext', () => ({ useCart: () => ({ itemCount: 2 }) }));

function Location() { return <output>{useLocation().search}</output>; }

it('names search and cart controls, and submits the real catalog search route', () => {
    render(<MemoryRouter><Navbar /><Location /></MemoryRouter>);
    expect(screen.getByRole('link', { name: 'Cart, 2 items' }).getAttribute('href')).toBe('/cart');
    const search = screen.getByRole('searchbox', { name: 'Search products' });
    fireEvent.change(search, { target: { value: 'desk lamp' } });
    fireEvent.submit(search.closest('form')!);
    expect(screen.getByRole('status').textContent).toBe('?search=desk%20lamp');
});
