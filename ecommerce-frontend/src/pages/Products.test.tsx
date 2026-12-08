import { fireEvent, render, screen } from '@testing-library/react';
import { MemoryRouter, useLocation } from 'react-router-dom';
import { expect, it, vi } from 'vitest';
import Products from './Products';

vi.mock('../api/categories', () => ({ categoriesApi: { getAll: vi.fn().mockResolvedValue({ data: [{ id: 7, name: 'Lighting', productCount: 3 }] }) } }));
vi.mock('../api/products', () => ({ productsApi: { getAll: vi.fn().mockResolvedValue({ data: { items: [], totalPages: 1 } }) } }));
function Location() { return <output>{useLocation().search}</output>; }

it('exposes keyboard-operable catalog filters with selected state and labeled prices', async () => {
    render(<MemoryRouter><Products /><Location /></MemoryRouter>);
    const category = await screen.findByRole('button', { name: /Lighting/ });
    fireEvent.click(category);
    expect(screen.getByRole('status').textContent).toContain('categoryId=7');
    expect(category.getAttribute('aria-pressed')).toBe('true');
    fireEvent.click(screen.getByRole('button', { name: 'Price: High to Low' }));
    expect(screen.getByRole('status').textContent).toContain('sortDescending=true');
    fireEvent.change(screen.getByRole('spinbutton', { name: 'Minimum price' }), { target: { value: '20' } });
    expect(screen.getByRole('status').textContent).toContain('minPrice=20');
});
