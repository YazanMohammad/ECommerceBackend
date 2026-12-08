import { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import toast from 'react-hot-toast';
import { useAuth } from '../context/AuthContext';

export default function Register() {
    const { register } = useAuth();
    const navigate = useNavigate();
    const [form, setForm] = useState({ firstName: '', lastName: '', email: '', password: '', confirmPassword: '' });
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState('');

    const handleSubmit = async (e: React.FormEvent) => {
        e.preventDefault();
        setError('');
        if (form.password !== form.confirmPassword) { setError('Passwords do not match'); return; }
        setLoading(true);
        try {
            await register(form);
            toast.success('Account created!');
            navigate('/');
        } catch (err: any) {
            setError(err.response?.data?.message || err.message || 'Registration failed');
        } finally { setLoading(false); }
    };

    return (
        <div className="auth-page">
            <div className="auth-card card-glass">
                <h1>Create Account</h1>
                <p>Join ShopVault today</p>
                {error && <div role="alert" className="badge badge-danger w-full" style={{ justifyContent: 'center', padding: '10px', marginBottom: 16 }}>{error}</div>}
                <form onSubmit={handleSubmit}>
                    <div className="form-row">
                        <div className="form-group">
                            <label className="form-label" htmlFor="register-firstName">First Name</label>
                            <input id="register-firstName" autoComplete="given-name" className="form-input" required value={form.firstName} onChange={(e) => setForm({ ...form, firstName: e.target.value })} />
                        </div>
                        <div className="form-group">
                            <label className="form-label" htmlFor="register-lastName">Last Name</label>
                            <input id="register-lastName" autoComplete="family-name" className="form-input" required value={form.lastName} onChange={(e) => setForm({ ...form, lastName: e.target.value })} />
                        </div>
                    </div>
                    <div className="form-group">
                        <label className="form-label" htmlFor="register-email">Email</label>
                        <input id="register-email" autoComplete="email" className="form-input" type="email" required value={form.email} onChange={(e) => setForm({ ...form, email: e.target.value })} placeholder="you@example.com" />
                    </div>
                    <div className="form-group">
                        <label className="form-label" htmlFor="register-password">Password</label>
                        <input id="register-password" autoComplete="new-password" className="form-input" type="password" required value={form.password} onChange={(e) => setForm({ ...form, password: e.target.value })} placeholder="••••••••" />
                    </div>
                    <div className="form-group">
                        <label className="form-label" htmlFor="register-confirmPassword">Confirm Password</label>
                        <input id="register-confirmPassword" autoComplete="new-password" className="form-input" type="password" required value={form.confirmPassword} onChange={(e) => setForm({ ...form, confirmPassword: e.target.value })} placeholder="••••••••" />
                    </div>
                    <button className="btn btn-primary btn-lg w-full" type="submit" disabled={loading}>
                        {loading ? 'Creating account...' : 'Create Account'}
                    </button>
                </form>
                <div className="auth-footer">
                    Already have an account? <Link to="/login">Sign in</Link>
                </div>
            </div>
        </div>
    );
}
