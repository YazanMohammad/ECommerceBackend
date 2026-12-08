import { fireEvent, render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { expect, it, vi } from 'vitest';
import Login from './Login';
import Register from './Register';

vi.mock('../context/AuthContext', () => ({ useAuth: () => ({ login: vi.fn(), register: vi.fn() }) }));

it('associates sign-in fields with visible labels and autofill purposes', () => {
    render(<MemoryRouter><Login /></MemoryRouter>);
    expect(screen.getByLabelText('Email').getAttribute('autocomplete')).toBe('email');
    expect(screen.getByLabelText('Password').getAttribute('autocomplete')).toBe('current-password');
});

it('labels registration fields and announces password validation', () => {
    render(<MemoryRouter><Register /></MemoryRouter>);
    fireEvent.change(screen.getByLabelText('Password'), { target: { value: 'one-password' } });
    fireEvent.change(screen.getByLabelText('Confirm Password'), { target: { value: 'another-password' } });
    fireEvent.submit(screen.getByRole('button', { name: 'Create Account' }).closest('form')!);
    expect(screen.getByRole('alert').textContent).toBe('Passwords do not match');
    expect(screen.getByLabelText('First Name').getAttribute('autocomplete')).toBe('given-name');
});
