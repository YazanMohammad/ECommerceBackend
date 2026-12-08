import { useEffect, useState } from 'react';
import { Plus, Pencil, Trash2 } from 'lucide-react';
import Modal from '../../components/Modal';
import toast from 'react-hot-toast';
import { couponsApi } from '../../api/coupons';
import { DiscountType, type CouponDto, type CreateCouponDto } from '../../types';

export default function AdminCoupons() {
    const [coupons, setCoupons] = useState<CouponDto[]>([]);
    const [loading, setLoading] = useState(true);
    const [showForm, setShowForm] = useState(false);
    const [editing, setEditing] = useState<CouponDto | null>(null);
    const blank: CreateCouponDto = { code: '', discountType: 0, discountValue: 0, minimumOrderAmount: 0, maximumDiscountAmount: undefined, usageLimit: undefined, startDate: '', endDate: '', isActive: true };
    const [form, setForm] = useState<CreateCouponDto>(blank);

    const load = () => {
        setLoading(true);
        couponsApi.getAll().then((res) => setCoupons(res.data?.items ?? []))
            .catch(() => { }).finally(() => setLoading(false));
    };
    useEffect(load, []);

    const openCreate = () => { setEditing(null); setForm(blank); setShowForm(true); };
    const openEdit = (c: CouponDto) => {
        setEditing(c);
        setForm({
            code: c.code, discountType: c.discountType, discountValue: c.discountValue,
            minimumOrderAmount: c.minimumOrderAmount ?? 0, maximumDiscountAmount: c.maximumDiscountAmount,
            usageLimit: c.usageLimit, startDate: c.startDate, endDate: c.endDate,
            isActive: c.isActive,
        });
        setShowForm(true);
    };

    const handleSubmit = async (e: React.FormEvent) => {
        e.preventDefault();
        try {
            if (editing) { await couponsApi.update(editing.id, form); toast.success('Updated'); }
            else { await couponsApi.create(form); toast.success('Created'); }
            setShowForm(false); load();
        } catch { toast.error('Failed'); }
    };

    const handleDelete = async (id: number) => {
        if (!confirm('Delete coupon?')) return;
        try { await couponsApi.delete(id); toast.success('Deleted'); load(); }
        catch { toast.error('Failed'); }
    };

    return (
        <div className="fade-in">
            <div className="admin-header">
                <h1>Coupons</h1>
                <button className="btn btn-primary" onClick={openCreate}><Plus size={16} /> Add Coupon</button>
            </div>

            {showForm && (
                <Modal title={editing ? 'Edit Coupon' : 'New Coupon'} onClose={() => setShowForm(false)}>
                        <h2>{editing ? 'Edit Coupon' : 'New Coupon'}</h2>
                        <form onSubmit={handleSubmit}>
                            <div className="form-row mb-md">
                                <div className="form-group"><label className="form-label" htmlFor="admincoupons-code">Code</label><input id="admincoupons-code" className="form-input" required value={form.code} onChange={(e) => setForm({ ...form, code: e.target.value.toUpperCase() })} /></div>
                                <div className="form-group">
                                    <label className="form-label" htmlFor="admincoupons-discount-type">Discount Type</label>
                                    <select id="admincoupons-discount-type" className="form-input" value={form.discountType} onChange={(e) => setForm({ ...form, discountType: parseInt(e.target.value) as DiscountType })}>
                                        <option value={DiscountType.Percentage}>Percentage</option><option value={DiscountType.FixedAmount}>Fixed Amount</option><option value={DiscountType.FreeShipping}>Free shipping</option>
                                    </select>
                                </div>
                            </div>
                            <div className="form-row mb-md">
                                <div className="form-group"><label className="form-label" htmlFor="admincoupons-value">Value</label><input id="admincoupons-value" className="form-input" type="number" step="0.01" required value={form.discountValue} onChange={(e) => setForm({ ...form, discountValue: parseFloat(e.target.value) })} /></div>
                                <div className="form-group"><label className="form-label" htmlFor="admincoupons-min-order">Min Order</label><input id="admincoupons-min-order" className="form-input" type="number" step="0.01" value={form.minimumOrderAmount ?? 0} onChange={(e) => setForm({ ...form, minimumOrderAmount: parseFloat(e.target.value) })} /></div>
                            </div>
                            <div className="form-row mb-md">
                                <div className="form-group"><label className="form-label" htmlFor="admincoupons-max-discount">Max Discount</label><input id="admincoupons-max-discount" className="form-input" type="number" step="0.01" value={form.maximumDiscountAmount ?? ''} onChange={(e) => setForm({ ...form, maximumDiscountAmount: e.target.value ? parseFloat(e.target.value) : undefined })} /></div>
                                <div className="form-group"><label className="form-label" htmlFor="admincoupons-usage-limit">Usage Limit</label><input id="admincoupons-usage-limit" className="form-input" type="number" value={form.usageLimit ?? ''} onChange={(e) => setForm({ ...form, usageLimit: e.target.value ? parseInt(e.target.value) : undefined })} /></div>
                            </div>
                            <div className="form-row mb-md">
                                <div className="form-group"><label className="form-label" htmlFor="admincoupons-start-date">Start Date (UTC)</label><input id="admincoupons-start-date" className="form-input" type="date" required value={form.startDate.substring(0, 10)} onChange={(e) => setForm({ ...form, startDate: e.target.value })} /></div>
                                <div className="form-group"><label className="form-label" htmlFor="admincoupons-end-date">End Date (UTC)</label><input id="admincoupons-end-date" className="form-input" type="date" required value={form.endDate.substring(0, 10)} onChange={(e) => setForm({ ...form, endDate: e.target.value })} /></div>
                            </div>
                            <label style={{ display: 'flex', alignItems: 'center', gap: 8, fontSize: 'var(--font-sm)' }}>
                                <input type="checkbox" checked={form.isActive} onChange={(e) => setForm({ ...form, isActive: e.target.checked })} /> Active
                            </label>
                            <div className="modal-actions">
                                <button type="button" className="btn btn-secondary" onClick={() => setShowForm(false)}>Cancel</button>
                                <button type="submit" className="btn btn-primary">{editing ? 'Update' : 'Create'}</button>
                            </div>
                        </form>
                </Modal>
            )}

            {loading ? <div className="loading-page"><div className="spinner" /></div> : (
                <div className="table-container" tabIndex={0} role="region" aria-label="Coupons table">
                    <table>
                        <thead><tr><th>Code</th><th>Type</th><th>Value</th><th>Used</th><th>Valid</th><th>Status</th><th></th></tr></thead>
                        <tbody>
                            {coupons.map((c) => (
                                <tr key={c.id}>
                                    <td style={{ fontWeight: 600, fontFamily: 'monospace' }}>{c.code}</td>
                                    <td>{c.discountType === DiscountType.FreeShipping ? 'Free shipping' : c.discountType === DiscountType.Percentage ? 'Percentage' : 'Fixed'}</td>
                                    <td style={{ color: 'var(--accent-light)' }}>{c.discountType === DiscountType.FreeShipping ? 'Shipping covered' : c.discountType === DiscountType.Percentage ? `${c.discountValue}%` : `$${c.discountValue}`}</td>
                                    <td>{c.timesUsed}{c.usageLimit ? `/${c.usageLimit}` : ''}</td>
                                    <td style={{ fontSize: 'var(--font-xs)' }}>{new Date(c.startDate).toLocaleDateString()} - {new Date(c.endDate).toLocaleDateString()}</td>
                                    <td><span className={`badge ${c.isActive ? 'badge-success' : 'badge-neutral'}`}>{c.isActive ? 'Active' : 'Inactive'}</span></td>
                                    <td>
                                        <div className="flex gap-sm">
                                            <button aria-label={`Edit ${c.code}`} className="btn btn-ghost btn-sm" onClick={() => openEdit(c)}><Pencil size={14} /></button>
                                            <button aria-label={`Delete ${c.code}`} className="btn btn-ghost btn-sm" onClick={() => handleDelete(c.id)}><Trash2 size={14} color="var(--danger)" /></button>
                                        </div>
                                    </td>
                                </tr>
                            ))}
                        </tbody>
                    </table>
                </div>
            )}
        </div>
    );
}
