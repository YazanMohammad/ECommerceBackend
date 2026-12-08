import { useEffect, useState } from 'react';
import { Plus, Pencil, Trash2 } from 'lucide-react';
import Modal from '../../components/Modal';
import toast from 'react-hot-toast';
import { categoriesApi } from '../../api/categories';
import type { CategoryDto, CreateCategoryDto } from '../../types';

export default function AdminCategories() {
    const [categories, setCategories] = useState<CategoryDto[]>([]);
    const [loading, setLoading] = useState(true);
    const [showForm, setShowForm] = useState(false);
    const [editing, setEditing] = useState<CategoryDto | null>(null);
    const [form, setForm] = useState<CreateCategoryDto>({ name: '', description: '', slug: '', parentCategoryId: undefined, imageUrl: '' });

    const load = () => {
        setLoading(true);
        categoriesApi.getAll().then((res) => setCategories(res.data ?? []))
            .catch(() => { }).finally(() => setLoading(false));
    };
    useEffect(load, []);

    const openCreate = () => { setEditing(null); setForm({ name: '', description: '', slug: '', parentCategoryId: undefined, imageUrl: '' }); setShowForm(true); };
    const openEdit = (c: CategoryDto) => { setEditing(c); setForm({ name: c.name, description: c.description ?? '', slug: c.slug, parentCategoryId: c.parentCategoryId ?? undefined, imageUrl: c.imageUrl ?? '' }); setShowForm(true); };

    const handleSubmit = async (e: React.FormEvent) => {
        e.preventDefault();
        try {
            if (editing) { await categoriesApi.update(editing.id, form); toast.success('Updated'); }
            else { await categoriesApi.create(form); toast.success('Created'); }
            setShowForm(false); load();
        } catch { toast.error('Failed to save'); }
    };

    const handleDelete = async (id: number) => {
        if (!confirm('Delete category?')) return;
        try { await categoriesApi.delete(id); toast.success('Deleted'); load(); }
        catch { toast.error('Failed to delete'); }
    };

    return (
        <div className="fade-in">
            <div className="admin-header">
                <h1>Categories</h1>
                <button className="btn btn-primary" onClick={openCreate}><Plus size={16} /> Add Category</button>
            </div>

            {showForm && (
                <Modal title={editing ? 'Edit Category' : 'New Category'} onClose={() => setShowForm(false)}>
                        <h2>{editing ? 'Edit Category' : 'New Category'}</h2>
                        <form onSubmit={handleSubmit}>
                            <div className="form-group mb-md"><label className="form-label" htmlFor="admincategories-name">Name</label><input id="admincategories-name" className="form-input" required value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })} /></div>
                            <div className="form-group mb-md"><label className="form-label" htmlFor="admincategories-slug">Slug</label><input id="admincategories-slug" className="form-input" required value={form.slug} onChange={(e) => setForm({ ...form, slug: e.target.value })} /></div>
                            <div className="form-group mb-md"><label className="form-label" htmlFor="admincategories-description">Description</label><textarea id="admincategories-description" className="form-input w-full" rows={2} value={form.description ?? ''} onChange={(e) => setForm({ ...form, description: e.target.value })} /></div>
                            <div className="form-group mb-md"><label className="form-label" htmlFor="admincategories-image-url">Image URL</label><input id="admincategories-image-url" className="form-input" value={form.imageUrl ?? ''} onChange={(e) => setForm({ ...form, imageUrl: e.target.value })} /></div>
                            <div className="form-group mb-md">
                                <label className="form-label" htmlFor="admincategories-parent-category">Parent Category</label>
                                <select id="admincategories-parent-category" className="form-input" value={form.parentCategoryId ?? ''} onChange={(e) => setForm({ ...form, parentCategoryId: e.target.value ? parseInt(e.target.value) : undefined })}>
                                    <option value="">None (Top Level)</option>
                                    {categories.filter((c) => c.id !== editing?.id).map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
                                </select>
                            </div>
                            <div className="modal-actions">
                                <button type="button" className="btn btn-secondary" onClick={() => setShowForm(false)}>Cancel</button>
                                <button type="submit" className="btn btn-primary">{editing ? 'Update' : 'Create'}</button>
                            </div>
                        </form>
                </Modal>
            )}

            {loading ? <div className="loading-page"><div className="spinner" /></div> : (
                <div className="table-container" tabIndex={0} role="region" aria-label="Categories table">
                    <table>
                        <thead><tr><th>Name</th><th>Slug</th><th>Products</th><th>Parent</th><th></th></tr></thead>
                        <tbody>
                            {categories.map((c) => (
                                <tr key={c.id}>
                                    <td style={{ fontWeight: 600 }}>{c.name}</td>
                                    <td style={{ color: 'var(--text-muted)' }}>{c.slug}</td>
                                    <td>{c.productCount}</td>
                                    <td>{categories.find((p) => p.id === c.parentCategoryId)?.name ?? '—'}</td>
                                    <td>
                                        <div className="flex gap-sm">
                                            <button aria-label={`Edit ${c.name}`} className="btn btn-ghost btn-sm" onClick={() => openEdit(c)}><Pencil size={14} /></button>
                                            <button aria-label={`Delete ${c.name}`} className="btn btn-ghost btn-sm" onClick={() => handleDelete(c.id)}><Trash2 size={14} color="var(--danger)" /></button>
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
