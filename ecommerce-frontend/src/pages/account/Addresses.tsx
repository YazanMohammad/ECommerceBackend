import { useEffect, useState } from 'react';
import { MapPin, Plus, Pencil, Trash2 } from 'lucide-react';
import Modal from '../../components/Modal';
import toast from 'react-hot-toast';
import { addressesApi } from '../../api/addresses';
import type { AddressDto, CreateAddressDto } from '../../types';

export default function Addresses() {
    const [addresses, setAddresses] = useState<AddressDto[]>([]);
    const [loading, setLoading] = useState(true);
    const [editing, setEditing] = useState<AddressDto | null>(null);
    const [showForm, setShowForm] = useState(false);
    const [form, setForm] = useState<CreateAddressDto>({
        fullName: '', phone: '', addressLine1: '', addressLine2: '', city: '', state: '', postalCode: '', country: '', isDefault: false,
    });

    const load = () => {
        setLoading(true);
        addressesApi.getAll().then((res) => setAddresses(res.data ?? []))
            .catch(() => { }).finally(() => setLoading(false));
    };
    useEffect(load, []);

    const openCreate = () => {
        setEditing(null);
        setForm({ fullName: '', phone: '', addressLine1: '', addressLine2: '', city: '', state: '', postalCode: '', country: '', isDefault: false });
        setShowForm(true);
    };

    const openEdit = (a: AddressDto) => {
        setEditing(a);
        setForm({ fullName: a.fullName, phone: a.phone, addressLine1: a.addressLine1, addressLine2: a.addressLine2, city: a.city, state: a.state, postalCode: a.postalCode, country: a.country, isDefault: a.isDefault });
        setShowForm(true);
    };

    const handleSubmit = async (e: React.FormEvent) => {
        e.preventDefault();
        try {
            if (editing) { await addressesApi.update(editing.id, form); toast.success('Updated'); }
            else { await addressesApi.create(form); toast.success('Created'); }
            setShowForm(false);
            load();
        } catch { toast.error('Failed to save'); }
    };

    const handleDelete = async (id: number) => {
        if (!confirm('Delete this address?')) return;
        try { await addressesApi.delete(id); toast.success('Deleted'); load(); }
        catch { toast.error('Failed to delete'); }
    };

    if (loading) return <div className="loading-page"><div className="spinner" /></div>;

    return (
        <div className="container page fade-in">
            <div className="page-header flex-between">
                <h1>My Addresses</h1>
                <button className="btn btn-primary" onClick={openCreate}><Plus size={16} /> Add Address</button>
            </div>

            {showForm && (
                <Modal title={editing ? 'Edit Address' : 'New Address'} onClose={() => setShowForm(false)}>
                        <h2>{editing ? 'Edit Address' : 'New Address'}</h2>
                        <form onSubmit={handleSubmit}>
                            <div className="form-row mb-md">
                                <div className="form-group"><label className="form-label" htmlFor="addresses-full-name">Full Name</label><input id="addresses-full-name" className="form-input" required value={form.fullName} onChange={(e) => setForm({ ...form, fullName: e.target.value })} /></div>
                                <div className="form-group"><label className="form-label" htmlFor="addresses-phone">Phone</label><input id="addresses-phone" className="form-input" required value={form.phone} onChange={(e) => setForm({ ...form, phone: e.target.value })} /></div>
                            </div>
                            <div className="form-group mb-md"><label className="form-label" htmlFor="addresses-address-line-1">Address Line 1</label><input id="addresses-address-line-1" className="form-input" required value={form.addressLine1} onChange={(e) => setForm({ ...form, addressLine1: e.target.value })} /></div>
                            <div className="form-group mb-md"><label className="form-label" htmlFor="addresses-address-line-2">Address Line 2</label><input id="addresses-address-line-2" className="form-input" value={form.addressLine2 ?? ''} onChange={(e) => setForm({ ...form, addressLine2: e.target.value })} /></div>
                            <div className="form-row mb-md">
                                <div className="form-group"><label className="form-label" htmlFor="addresses-city">City</label><input id="addresses-city" className="form-input" required value={form.city} onChange={(e) => setForm({ ...form, city: e.target.value })} /></div>
                                <div className="form-group"><label className="form-label" htmlFor="addresses-state">State</label><input id="addresses-state" className="form-input" required value={form.state} onChange={(e) => setForm({ ...form, state: e.target.value })} /></div>
                            </div>
                            <div className="form-row mb-md">
                                <div className="form-group"><label className="form-label" htmlFor="addresses-postal-code">Postal Code</label><input id="addresses-postal-code" className="form-input" required value={form.postalCode} onChange={(e) => setForm({ ...form, postalCode: e.target.value })} /></div>
                                <div className="form-group"><label className="form-label" htmlFor="addresses-country">Country</label><input id="addresses-country" className="form-input" required value={form.country} onChange={(e) => setForm({ ...form, country: e.target.value })} /></div>
                            </div>
                            <label style={{ display: 'flex', alignItems: 'center', gap: 8, fontSize: 'var(--font-sm)' }}>
                                <input type="checkbox" checked={form.isDefault} onChange={(e) => setForm({ ...form, isDefault: e.target.checked })} /> Default address
                            </label>
                            <div className="modal-actions">
                                <button type="button" className="btn btn-secondary" onClick={() => setShowForm(false)}>Cancel</button>
                                <button type="submit" className="btn btn-primary">{editing ? 'Update' : 'Create'}</button>
                            </div>
                        </form>
                </Modal>
            )}

            {addresses.length === 0 ? (
                <div className="empty-state"><MapPin size={48} /><h3>No addresses saved</h3></div>
            ) : (
                <div className="grid grid-2">
                    {addresses.map((a) => (
                        <div key={a.id} className="card">
                            <div className="flex-between mb-md">
                                <h3 style={{ fontWeight: 600, display: 'flex', alignItems: 'center', gap: 8 }}>
                                    {a.fullName} {a.isDefault && <span className="badge badge-info">Default</span>}
                                </h3>
                                <div className="flex gap-sm">
                                    <button aria-label={`Edit address for ${a.fullName}`} className="btn btn-ghost btn-sm" onClick={() => openEdit(a)}><Pencil size={14} /></button>
                                    <button aria-label={`Delete address for ${a.fullName}`} className="btn btn-ghost btn-sm" onClick={() => handleDelete(a.id)}><Trash2 size={14} color="var(--danger)" /></button>
                                </div>
                            </div>
                            <p style={{ fontSize: 'var(--font-sm)', color: 'var(--text-secondary)', lineHeight: 1.6 }}>
                                {a.addressLine1}{a.addressLine2 ? `, ${a.addressLine2}` : ''}<br />
                                {a.city}, {a.state} {a.postalCode}<br />
                                {a.country}<br />
                                {a.phone}
                            </p>
                        </div>
                    ))}
                </div>
            )}
        </div>
    );
}
