import { useEffect, useState } from 'react';
import { Plus, Pencil, Trash2 } from 'lucide-react';
import Modal from '../../components/Modal';
import toast from 'react-hot-toast';
import { bannersApi } from '../../api/banners';
import type { BannerDto, CreateBannerDto } from '../../types';

export default function AdminBanners() {
    const [banners, setBanners] = useState<BannerDto[]>([]);
    const [loading, setLoading] = useState(true);
    const [showForm, setShowForm] = useState(false);
    const [editing, setEditing] = useState<BannerDto | null>(null);
    const blank: CreateBannerDto = { title: '', subtitle: '', imageUrl: '', linkUrl: '', position: 'hero', isActive: true, displayOrder: 0 };
    const [form, setForm] = useState<CreateBannerDto>(blank);

    const load = () => {
        setLoading(true);
        bannersApi.getAll().then((res) => setBanners(res.data ?? []))
            .catch(() => { }).finally(() => setLoading(false));
    };
    useEffect(load, []);

    const openCreate = () => { setEditing(null); setForm(blank); setShowForm(true); };
    const openEdit = (b: BannerDto) => {
        setEditing(b);
        setForm({ title: b.title, subtitle: b.subtitle ?? '', imageUrl: b.imageUrl, linkUrl: b.linkUrl ?? '', position: b.position, isActive: b.isActive, displayOrder: b.displayOrder });
        setShowForm(true);
    };

    const handleSubmit = async (e: React.FormEvent) => {
        e.preventDefault();
        try {
            if (editing) { await bannersApi.update(editing.id, form); toast.success('Updated'); }
            else { await bannersApi.create(form); toast.success('Created'); }
            setShowForm(false); load();
        } catch { toast.error('Failed to save'); }
    };

    const handleDelete = async (id: number) => {
        if (!confirm('Delete banner?')) return;
        try { await bannersApi.delete(id); toast.success('Deleted'); load(); }
        catch { toast.error('Failed'); }
    };

    return (
        <div className="fade-in">
            <div className="admin-header">
                <h1>Banners</h1>
                <button className="btn btn-primary" onClick={openCreate}><Plus size={16} /> Add Banner</button>
            </div>

            {showForm && (
                <Modal title={editing ? 'Edit Banner' : 'New Banner'} onClose={() => setShowForm(false)}>
                        <h2>{editing ? 'Edit Banner' : 'New Banner'}</h2>
                        <form onSubmit={handleSubmit}>
                            <div className="form-group mb-md"><label className="form-label" htmlFor="adminbanners-title">Title</label><input id="adminbanners-title" className="form-input" required value={form.title} onChange={(e) => setForm({ ...form, title: e.target.value })} /></div>
                            <div className="form-group mb-md"><label className="form-label" htmlFor="adminbanners-subtitle">Subtitle</label><input id="adminbanners-subtitle" className="form-input" value={form.subtitle ?? ''} onChange={(e) => setForm({ ...form, subtitle: e.target.value })} /></div>
                            <div className="form-group mb-md"><label className="form-label" htmlFor="adminbanners-image-url">Image URL</label><input id="adminbanners-image-url" className="form-input" required value={form.imageUrl} onChange={(e) => setForm({ ...form, imageUrl: e.target.value })} /></div>
                            <div className="form-group mb-md"><label className="form-label" htmlFor="adminbanners-link-url">Link URL</label><input id="adminbanners-link-url" className="form-input" value={form.linkUrl ?? ''} onChange={(e) => setForm({ ...form, linkUrl: e.target.value })} /></div>
                            <div className="form-row mb-md">
                                <div className="form-group">
                                    <label className="form-label" htmlFor="adminbanners-position">Position</label>
                                    <select id="adminbanners-position" className="form-input" value={form.position} onChange={(e) => setForm({ ...form, position: e.target.value })}>
                                        <option value="hero">Hero</option><option value="sidebar">Sidebar</option><option value="banner">Banner</option>
                                    </select>
                                </div>
                                <div className="form-group"><label className="form-label" htmlFor="adminbanners-display-order">Display Order</label><input id="adminbanners-display-order" className="form-input" type="number" value={form.displayOrder} onChange={(e) => setForm({ ...form, displayOrder: parseInt(e.target.value) })} /></div>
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
                <div className="table-container" tabIndex={0} role="region" aria-label="Banners table">
                    <table>
                        <thead><tr><th>Title</th><th>Position</th><th>Order</th><th>Status</th><th></th></tr></thead>
                        <tbody>
                            {banners.map((b) => (
                                <tr key={b.id}>
                                    <td style={{ fontWeight: 600 }}>{b.title}</td>
                                    <td className="badge badge-neutral">{b.position}</td>
                                    <td>{b.displayOrder}</td>
                                    <td><span className={`badge ${b.isActive ? 'badge-success' : 'badge-neutral'}`}>{b.isActive ? 'Active' : 'Inactive'}</span></td>
                                    <td>
                                        <div className="flex gap-sm">
                                            <button aria-label={`Edit ${b.title}`} className="btn btn-ghost btn-sm" onClick={() => openEdit(b)}><Pencil size={14} /></button>
                                            <button aria-label={`Delete ${b.title}`} className="btn btn-ghost btn-sm" onClick={() => handleDelete(b.id)}><Trash2 size={14} color="var(--danger)" /></button>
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
