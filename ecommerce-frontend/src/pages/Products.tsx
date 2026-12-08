import { useEffect, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { SlidersHorizontal } from 'lucide-react';
import { productsApi } from '../api/products';
import { categoriesApi } from '../api/categories';
import ProductCard from '../components/ProductCard';
import Pagination from '../components/Pagination';
import type { ProductDto, CategoryDto, ProductQueryParameters } from '../types';

export default function Products() {
    const [searchParams, setSearchParams] = useSearchParams();
    const [products, setProducts] = useState<ProductDto[]>([]);
    const [categories, setCategories] = useState<CategoryDto[]>([]);
    const [totalPages, setTotalPages] = useState(1);
    const [loading, setLoading] = useState(true);

    const page = parseInt(searchParams.get('page') || '1');
    const categoryId = searchParams.get('categoryId') ? parseInt(searchParams.get('categoryId')!) : undefined;
    const search = searchParams.get('search') || undefined;
    const sortBy = searchParams.get('sortBy') || undefined;
    const sortDescending = searchParams.get('sortDescending') === 'true';
    const isFeatured = searchParams.get('isFeatured') === 'true' ? true : undefined;
    const minPrice = searchParams.get('minPrice') ? parseFloat(searchParams.get('minPrice')!) : undefined;
    const maxPrice = searchParams.get('maxPrice') ? parseFloat(searchParams.get('maxPrice')!) : undefined;

    useEffect(() => {
        categoriesApi.getAll().then((res) => setCategories(res.data ?? [])).catch(() => { });
    }, []);

    useEffect(() => {
        setLoading(true);
        const params: ProductQueryParameters = {
            page, pageSize: 12, categoryId, search, sortBy, sortDescending, isFeatured, minPrice, maxPrice, isActive: true,
        };
        productsApi.getAll(params).then((res) => {
            setProducts(res.data?.items ?? []);
            setTotalPages(res.data?.totalPages ?? 1);
        }).catch(() => { })
            .finally(() => setLoading(false));
    }, [page, categoryId, search, sortBy, sortDescending, isFeatured, minPrice, maxPrice]);

    const updateParam = (key: string, value: string | undefined) => {
        const p = new URLSearchParams(searchParams);
        if (value) p.set(key, value); else p.delete(key);
        if (key !== 'page') p.set('page', '1');
        setSearchParams(p);
    };

    return (
        <div className="container page fade-in">
            <div className="page-header">
                <h1>Products</h1>
                <p>{search ? `Results for "${search}"` : 'Browse our collection'}</p>
            </div>

            <div className="catalog-layout">
                {/* Sidebar */}
                <div className="sidebar">
                    <div className="sidebar-section">
                        <h3><SlidersHorizontal size={14} style={{ verticalAlign: 'middle', marginRight: 6 }} />Categories</h3>
                        <button type="button" aria-pressed={!categoryId}
                            className={`sidebar-option ${!categoryId ? 'active' : ''}`}
                            onClick={() => updateParam('categoryId', undefined)}
                        >All Categories</button>
                        {categories.map((c) => (
                            <button type="button" aria-pressed={categoryId === c.id}
                                key={c.id}
                                className={`sidebar-option ${categoryId === c.id ? 'active' : ''}`}
                                onClick={() => updateParam('categoryId', String(c.id))}
                            >
                                {c.name} <span style={{ marginLeft: 'auto' }}>({c.productCount})</span>
                            </button>
                        ))}
                    </div>

                    <div className="sidebar-section">
                        <h3>Sort By</h3>
                        {[
                            { label: 'Newest', value: 'createdAt', desc: true },
                            { label: 'Price: Low to High', value: 'price', desc: false },
                            { label: 'Price: High to Low', value: 'price', desc: true },
                            { label: 'Top Rated', value: 'averageRating', desc: true },
                        ].map((opt) => (
                            <button type="button" aria-pressed={sortBy === opt.value && sortDescending === opt.desc}
                                key={opt.label}
                                className={`sidebar-option ${sortBy === opt.value && sortDescending === opt.desc ? 'active' : ''}`}
                                onClick={() => {
                                    const p = new URLSearchParams(searchParams);
                                    p.set('sortBy', opt.value);
                                    p.set('sortDescending', String(opt.desc));
                                    p.set('page', '1');
                                    setSearchParams(p);
                                }}
                            >{opt.label}</button>
                        ))}
                    </div>

                    <div className="sidebar-section">
                        <h3>Price Range</h3>
                        <div style={{ display: 'flex', gap: 8, alignItems: 'center' }}>
                            <input
                                type="number"
                                className="form-input"
                                placeholder="Min"
                                aria-label="Minimum price"
                                style={{ width: 80 }}
                                value={minPrice ?? ''}
                                onChange={(e) => updateParam('minPrice', e.target.value || undefined)}
                            />
                            <span style={{ color: 'var(--text-muted)' }}>-</span>
                            <input
                                type="number"
                                className="form-input"
                                placeholder="Max"
                                aria-label="Maximum price"
                                style={{ width: 80 }}
                                value={maxPrice ?? ''}
                                onChange={(e) => updateParam('maxPrice', e.target.value || undefined)}
                            />
                        </div>
                    </div>
                </div>

                {/* Product Grid */}
                <div style={{ flex: 1 }}>
                    {loading ? (
                        <div className="loading-page"><div className="spinner" /></div>
                    ) : products.length === 0 ? (
                        <div className="empty-state">
                            <h3>No products found</h3>
                            <p>Try adjusting your filters or search terms.</p>
                        </div>
                    ) : (
                        <>
                            <div className="grid grid-3">
                                {products.map((p) => <ProductCard key={p.id} product={p} />)}
                            </div>
                            <Pagination page={page} totalPages={totalPages} onPageChange={(p) => updateParam('page', String(p))} />
                        </>
                    )}
                </div>
            </div>
        </div>
    );
}
