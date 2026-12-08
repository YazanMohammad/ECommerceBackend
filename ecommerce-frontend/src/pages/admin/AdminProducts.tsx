import { useEffect, useState } from 'react';
import { Plus, Pencil, Trash2, Package } from 'lucide-react';
import Modal from '../../components/Modal';
import toast from 'react-hot-toast';
import { productsApi } from '../../api/products';
import { categoriesApi } from '../../api/categories';
import Pagination from '../../components/Pagination';
import type { ProductDto, CategoryDto, CreateProductDto } from '../../types';

export default function AdminProducts() {
    const [products, setProducts] = useState<ProductDto[]>([]);
    const [categories, setCategories] = useState<CategoryDto[]>([]);
    const [page, setPage] = useState(1);
    const [totalPages, setTotalPages] = useState(1);
    const [loading, setLoading] = useState(true);
    const [showForm, setShowForm] = useState(false);
    const [editing, setEditing] = useState<ProductDto | null>(null);
    const [search, setSearch] = useState('');
    const blankForm: CreateProductDto = {
        name: '', slug: '', shortDescription: '', description: '', price: 0, compareAtPrice: undefined,
        sku: '', stockQuantity: 0, categoryId: 0, isActive: true, isFeatured: false,
        images: [], variants: [],
    };
    const [form, setForm] = useState<CreateProductDto>(blankForm);

    const load = () => {
        setLoading(true);
        productsApi.getAll({ page, pageSize: 10, search: search || undefined }).then((res) => {
            setProducts(res.data?.items ?? []);
            setTotalPages(res.data?.totalPages ?? 1);
        }).catch(() => { }).finally(() => setLoading(false));
    };

    useEffect(() => { categoriesApi.getAll().then((r) => setCategories(r.data ?? [])).catch(() => { }); }, []);
    useEffect(load, [page, search]);

    const openCreate = () => {
        setEditing(null);
        setForm(blankForm);
        setShowForm(true);
    };

    const openEdit = (p: ProductDto) => {
        setEditing(p);
        setForm({
            name: p.name, slug: p.slug, shortDescription: p.shortDescription ?? '', description: '',
            price: p.price, compareAtPrice: p.compareAtPrice, sku: p.sku,
            stockQuantity: p.stockQuantity, categoryId: p.categoryId, isActive: p.isActive,
            isFeatured: p.isFeatured, images: [], variants: [],
        });
        setShowForm(true);
    };

    const handleSubmit = async (e: React.FormEvent) => {
        e.preventDefault();
        try {
            if (editing) { await productsApi.update(editing.id, form); toast.success('Updated'); }
            else { await productsApi.create(form); toast.success('Created'); }
            setShowForm(false);
            load();
        } catch { toast.error('Failed to save product'); }
    };

    const handleDelete = async (id: number) => {
        if (!confirm('Delete product?')) return;
        try { await productsApi.delete(id); toast.success('Deleted'); load(); }
        catch { toast.error('Failed to delete'); }
    };

    return (
        <div className="fade-in">
            <div className="admin-header">
                <h1>Products</h1>
                <button className="btn btn-primary" onClick={openCreate}><Plus size={16} /> Add Product</button>
            </div>

            <div style={{ marginBottom: 16 }}>
                <input aria-label="Search products" type="search" className="form-input" style={{ maxWidth: 300 }} placeholder="Search products..." value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} />
            </div>

            {showForm && (
                <Modal title={editing ? 'Edit Product' : 'New Product'} onClose={() => setShowForm(false)} style={{ maxWidth: 640 }}>
                        <h2>{editing ? 'Edit Product' : 'New Product'}</h2>
                        <form onSubmit={handleSubmit}>
                            <div className="form-row mb-md">
                                <div className="form-group"><label className="form-label" htmlFor="adminproducts-name">Name</label><input id="adminproducts-name" className="form-input" required value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })} /></div>
                                <div className="form-group"><label className="form-label" htmlFor="adminproducts-slug">Slug</label><input id="adminproducts-slug" className="form-input" required value={form.slug} onChange={(e) => setForm({ ...form, slug: e.target.value })} /></div>
                            </div>
                            <div className="form-group mb-md"><label className="form-label" htmlFor="adminproducts-short-description">Short Description</label><input id="adminproducts-short-description" className="form-input" value={form.shortDescription ?? ''} onChange={(e) => setForm({ ...form, shortDescription: e.target.value })} /></div>
                            <div className="form-group mb-md"><label className="form-label" htmlFor="adminproducts-description">Description</label><textarea id="adminproducts-description" className="form-input w-full" rows={3} value={form.description ?? ''} onChange={(e) => setForm({ ...form, description: e.target.value })} /></div>
                            <div className="form-row mb-md">
                                <div className="form-group"><label className="form-label" htmlFor="adminproducts-price">Price</label><input id="adminproducts-price" className="form-input" type="number" step="0.01" required value={form.price} onChange={(e) => setForm({ ...form, price: parseFloat(e.target.value) })} /></div>
                                <div className="form-group"><label className="form-label" htmlFor="adminproducts-compare-price">Compare Price</label><input id="adminproducts-compare-price" className="form-input" type="number" step="0.01" value={form.compareAtPrice ?? ''} onChange={(e) => setForm({ ...form, compareAtPrice: e.target.value ? parseFloat(e.target.value) : undefined })} /></div>
                            </div>
                            <div className="form-row mb-md">
                                <div className="form-group"><label className="form-label" htmlFor="adminproducts-sku">SKU</label><input id="adminproducts-sku" className="form-input" required value={form.sku} onChange={(e) => setForm({ ...form, sku: e.target.value })} /></div>
                                <div className="form-group"><label className="form-label" htmlFor="adminproducts-stock">Stock</label><input id="adminproducts-stock" className="form-input" type="number" required value={form.stockQuantity} onChange={(e) => setForm({ ...form, stockQuantity: parseInt(e.target.value) })} /></div>
                            </div>
                            <div className="form-row mb-md">
                                <div className="form-group">
                                    <label className="form-label" htmlFor="adminproducts-category">Category</label>
                                    <select id="adminproducts-category" className="form-input" value={form.categoryId} onChange={(e) => setForm({ ...form, categoryId: parseInt(e.target.value) })}>
                                        <option value={0}>Select...</option>
                                        {categories.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
                                    </select>
                                </div>
                                <div className="form-group" style={{ display: 'flex', flexDirection: 'column', justifyContent: 'flex-end', gap: 8 }}>
                                    <label style={{ fontSize: 'var(--font-sm)', display: 'flex', alignItems: 'center', gap: 6 }}>
                                        <input type="checkbox" checked={form.isActive} onChange={(e) => setForm({ ...form, isActive: e.target.checked })} /> Active
                                    </label>
                                    <label style={{ fontSize: 'var(--font-sm)', display: 'flex', alignItems: 'center', gap: 6 }}>
                                        <input type="checkbox" checked={form.isFeatured} onChange={(e) => setForm({ ...form, isFeatured: e.target.checked })} /> Featured
                                    </label>
                                </div>
                            </div>
                            <div className="modal-actions">
                                <button type="button" className="btn btn-secondary" onClick={() => setShowForm(false)}>Cancel</button>
                                <button type="submit" className="btn btn-primary">{editing ? 'Update' : 'Create'}</button>
                            </div>
                        </form>
                </Modal>
            )}

            {loading ? <div className="loading-page"><div className="spinner" /></div> : (
                <>
                    <div className="table-container" tabIndex={0} role="region" aria-label="Products table">
                        <table>
                            <thead><tr><th></th><th>Name</th><th>SKU</th><th>Price</th><th>Stock</th><th>Category</th><th>Status</th><th></th></tr></thead>
                            <tbody>
                                {products.map((p) => (
                                    <tr key={p.id}>
                                        <td style={{ width: 48 }}>
                                            {p.primaryImageUrl ? <img src={p.primaryImageUrl} alt="" style={{ width: 36, height: 36, borderRadius: 6, objectFit: 'cover' }} />
                                                : <Package size={20} color="var(--text-muted)" />}
                                        </td>
                                        <td style={{ fontWeight: 600 }}>{p.name}</td>
                                        <td style={{ color: 'var(--text-muted)' }}>{p.sku}</td>
                                        <td style={{ color: 'var(--accent-light)' }}>${p.price.toFixed(2)}</td>
                                        <td>{p.stockQuantity}</td>
                                        <td>{p.categoryName}</td>
                                        <td>
                                            <span className={`badge ${p.isActive ? 'badge-success' : 'badge-neutral'}`}>{p.isActive ? 'Active' : 'Inactive'}</span>
                                        </td>
                                        <td>
                                            <div className="flex gap-sm">
                                                <button aria-label={`Edit ${p.name}`} className="btn btn-ghost btn-sm" onClick={() => openEdit(p)}><Pencil size={14} /></button>
                                                <button aria-label={`Delete ${p.name}`} className="btn btn-ghost btn-sm" onClick={() => handleDelete(p.id)}><Trash2 size={14} color="var(--danger)" /></button>
                                            </div>
                                        </td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    </div>
                    <Pagination page={page} totalPages={totalPages} onPageChange={setPage} />
                </>
            )}
        </div>
    );
}
