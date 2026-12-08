import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ArrowRight } from 'lucide-react';
import { productsApi } from '../api/products';
import { categoriesApi } from '../api/categories';
import { bannersApi } from '../api/banners';
import ProductCard from '../components/ProductCard';
import type { ProductDto, CategoryDto, BannerDto } from '../types';

export default function Home() {
    const [featured, setFeatured] = useState<ProductDto[]>([]);
    const [newest, setNewest] = useState<ProductDto[]>([]);
    const [categories, setCategories] = useState<CategoryDto[]>([]);
    const [banners, setBanners] = useState<BannerDto[]>([]);
    const [loading, setLoading] = useState(true);

    useEffect(() => {
        Promise.all([
            productsApi.getAll({ isFeatured: true, pageSize: 8 }),
            productsApi.getAll({ sortBy: 'createdAt', sortDescending: true, pageSize: 4 }),
            categoriesApi.getAll(),
            bannersApi.getActive('hero'),
        ]).then(([featRes, newRes, catRes, banRes]) => {
            setFeatured(featRes.data?.items ?? []);
            setNewest(newRes.data?.items ?? []);
            setCategories((catRes.data ?? []).slice(0, 6));
            setBanners(banRes.data ?? []);
        }).catch(() => { })
            .finally(() => setLoading(false));
    }, []);

    const heroBanner = banners[0];

    if (loading) return <div className="loading-page"><div className="spinner" /></div>;

    return (
        <div className="fade-in">
            {/* Hero */}
            <div className="container" style={{ paddingTop: 32 }}>
                <div className="hero">

                    {heroBanner ? (
                        <div className="hero-content">
                            <h1>{heroBanner.title}</h1>
                            {heroBanner.subtitle && <p>{heroBanner.subtitle}</p>}
                            <Link to={heroBanner.linkUrl || '/products'} className="btn btn-primary btn-lg">
                                Shop Now <ArrowRight size={18} />
                            </Link>
                        </div>
                    ) : (
                        <div className="hero-content">
                            <h1>Find your next favourite.</h1>
                            <p>Explore products, browse categories, and find what works for you.</p>
                            <Link to="/products" className="btn btn-primary btn-lg">
                                Shop Now <ArrowRight size={18} />
                            </Link>
                        </div>
                    )}
                </div>
            </div>


            {/* Categories */}
            {categories.length > 0 && (
                <div className="container mb-lg">
                    <div className="section-header">
                        <h2>Shop by Category</h2>
                        <Link to="/products">View All <ArrowRight size={14} style={{ verticalAlign: 'middle' }} /></Link>
                    </div>
                    <div className="grid grid-3">
                        {categories.map((cat) => (
                            <Link to={`/products?categoryId=${cat.id}`} key={cat.id} className="category-card">
                                <div>
                                    <h3>{cat.name}</h3>
                                    <span>{cat.productCount} products</span>
                                </div>
                            </Link>
                        ))}
                    </div>
                </div>
            )}

            {/* Featured Products */}
            {featured.length > 0 && (
                <div className="container mb-lg">
                    <div className="section-header">
                        <h2>Featured Products</h2>
                        <Link to="/products?isFeatured=true">View All <ArrowRight size={14} style={{ verticalAlign: 'middle' }} /></Link>
                    </div>
                    <div className="grid grid-4">
                        {featured.map((p) => <ProductCard key={p.id} product={p} />)}
                    </div>
                </div>
            )}

            {/* New Arrivals */}
            {newest.length > 0 && (
                <div className="container">
                    <div className="section-header">
                        <h2>New Arrivals</h2>
                        <Link to="/products?sortBy=createdAt&sortDescending=true">View All <ArrowRight size={14} style={{ verticalAlign: 'middle' }} /></Link>
                    </div>
                    <div className="grid grid-4">
                        {newest.map((p) => <ProductCard key={p.id} product={p} />)}
                    </div>
                </div>
            )}
        </div>
    );
}
