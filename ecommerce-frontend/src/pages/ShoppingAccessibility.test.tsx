import { fireEvent, render, screen } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { expect, it, vi } from 'vitest';
import ProductDetail from './ProductDetail';
import Cart from './Cart';
import Checkout from './Checkout';

const { updateItem, addToCart } = vi.hoisted(() => ({ updateItem: vi.fn(), addToCart: vi.fn() }));
vi.mock('../context/AuthContext', () => ({ useAuth: () => ({ user: { id: 'test' } }) }));
vi.mock('../context/CartContext', () => ({ useCart: () => ({ addToCart, updateItem, cart: { itemCount: 1, subTotal: 25, items: [{ id: 5, productName: 'Test lamp', productPrice: 25, totalPrice: 25, quantity: 1 }] } }) }));
vi.mock('../api/products', () => ({ productsApi: { getBySlug: vi.fn().mockResolvedValue({ data: { id: 1, name: 'Test lamp', categoryName: 'Test category', price: 25, averageRating: 0, reviewCount: 0, sku: 'TEST', stockQuantity: 5, images: [{ id: 1, url: '/first.jpg' }, { id: 2, url: '/second.jpg' }], variants: [] } }) } }));
vi.mock('../api/reviews', () => ({ reviewsApi: { getByProduct: vi.fn().mockResolvedValue({ data: { items: [] } }) } }));
vi.mock('../api/addresses', () => ({ addressesApi: { getAll: vi.fn().mockResolvedValue({ data: [{ id: 1, fullName: 'Test One', addressLine1: 'First address' }, { id: 2, fullName: 'Test Two', addressLine1: 'Second address' }] }) } }));

it('lets keyboard users select gallery images and named product quantity controls', async () => {
    render(<MemoryRouter initialEntries={['/products/test']}><Routes><Route path="/products/:slug" element={<ProductDetail />} /></Routes></MemoryRouter>);
    const second = await screen.findByRole('button', { name: 'View image 2' });
    fireEvent.click(second);
    expect(second.getAttribute('aria-pressed')).toBe('true');
    expect(screen.getAllByRole('img')[0].getAttribute('src')).toBe('/second.jpg');
    fireEvent.click(screen.getByRole('button', { name: 'Increase quantity' }));
    fireEvent.click(screen.getByRole('button', { name: 'Add to Cart' }));
    expect(addToCart).toHaveBeenCalledWith({ productId: 1, productVariantId: undefined, quantity: 2 });
});

it('names cart quantity and removal actions without changing API inputs', () => {
    render(<MemoryRouter><Cart /></MemoryRouter>);
    fireEvent.click(screen.getByRole('button', { name: 'Increase quantity for Test lamp' }));
    expect(updateItem).toHaveBeenCalledWith(5, 2);
    expect(screen.getByRole('button', { name: 'Remove Test lamp' })).toBeTruthy();
});

it('exposes selected checkout addresses as named buttons', async () => {
    render(<MemoryRouter><Checkout /></MemoryRouter>);
    const second = await screen.findByRole('button', { name: /Test Two/ });
    fireEvent.click(second);
    expect(second.getAttribute('aria-pressed')).toBe('true');
    expect(screen.getByRole('button', { name: /Test One/ }).getAttribute('aria-pressed')).toBe('false');
});
