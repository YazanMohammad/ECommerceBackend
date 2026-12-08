import { render, screen } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { expect, it, vi } from 'vitest';
import { StorefrontLayout } from './App';
import AdminLayout from './pages/admin/AdminLayout';

vi.mock('./components/Navbar', () => ({ default: () => <nav aria-label="Store navigation" /> }));
vi.mock('./components/Footer', () => ({ default: () => <footer /> }));

it('provides a skip link to the storefront main content', () => {
    render(<MemoryRouter><Routes><Route element={<StorefrontLayout />}><Route path="/" element={<h1>Store</h1>} /></Route></Routes></MemoryRouter>);
    const main = screen.getByRole('main');
    expect(screen.getByRole('link', { name: 'Skip to content' }).getAttribute('href')).toBe(`#${main.id}`);
});

it('offers both account routes within the account area', () => {
    render(<MemoryRouter initialEntries={['/account/orders']}><Routes><Route element={<StorefrontLayout />}><Route path="/account/orders" element={<h1>Orders</h1>} /></Route></Routes></MemoryRouter>);
    expect(screen.getByRole('navigation', { name: 'Account navigation' })).toBeTruthy();
    expect(screen.getByRole('link', { name: 'Orders' }).getAttribute('aria-current')).toBe('page');
    expect(screen.getByRole('link', { name: 'Addresses' }).getAttribute('href')).toBe('/account/addresses');
});

it('names the operational admin navigation', () => {
    render(<MemoryRouter><AdminLayout /></MemoryRouter>);
    expect(screen.getByRole('navigation', { name: 'Admin navigation' })).toBeTruthy();
});
