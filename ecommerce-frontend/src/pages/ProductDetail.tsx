import { useEffect, useState } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { Star, ShoppingCart, Package, ChevronLeft } from 'lucide-react';
import toast from 'react-hot-toast';
import { productsApi } from '../api/products';
import { reviewsApi } from '../api/reviews';
import { useAuth } from '../context/AuthContext';
import { useCart } from '../context/CartContext';
import type { ProductDetailDto, ReviewDto, ProductVariantDto } from '../types';

export default function ProductDetail() {
    const { slug } = useParams<{ slug: string }>();
    const navigate = useNavigate();
    const { user } = useAuth();
    const { addToCart } = useCart();
    const [product, setProduct] = useState<ProductDetailDto | null>(null);
    const [reviews, setReviews] = useState<ReviewDto[]>([]);
    const [selectedImage, setSelectedImage] = useState(0);
    const [selectedVariant, setSelectedVariant] = useState<ProductVariantDto | null>(null);
    const [quantity, setQuantity] = useState(1);
    const [loading, setLoading] = useState(true);
    const [adding, setAdding] = useState(false);

    useEffect(() => {
        if (!slug) return;
        setLoading(true);
        productsApi.getBySlug(slug).then((res) => {
            if (res.data) {
                setProduct(res.data);
                reviewsApi.getByProduct(res.data.id, { pageSize: 10 })
                    .then((rRes) => setReviews(rRes.data?.items ?? []))
                    .catch(() => { });
            }
        }).catch(() => navigate('/products'))
            .finally(() => setLoading(false));
    }, [slug, navigate]);

    const handleAddToCart = async () => {
        if (!user) { navigate('/login'); return; }
        if (!product) return;
        setAdding(true);
        try {
            await addToCart({
                productId: product.id,
                productVariantId: selectedVariant?.id,
                quantity,
            });
            toast.success('Added to cart!');
        } catch { toast.error('Failed to add to cart'); }
        finally { setAdding(false); }
    };

    if (loading) return <div className="loading-page"><div className="spinner" /></div>;
    if (!product) return <div className="empty-state"><h3>Product not found</h3></div>;

    const images = product.images.length > 0 ? product.images : [{ id: 0, url: '', altText: product.name, displayOrder: 0, isPrimary: true }];
    const activeVariants = product.variants.filter((v) => v.isActive);
    const finalPrice = product.price + (selectedVariant?.priceAdjustment ?? 0);

    return (
        <div className="container page fade-in">
            <button onClick={() => navigate(-1)} className="btn btn-ghost mb-lg">
                <ChevronLeft size={18} /> Back
            </button>

            <div className="product-detail">
                {/* Gallery */}
                <div className="product-gallery">
                    <div className="product-gallery-main">
                        {images[selectedImage]?.url ? (
                            <img src={images[selectedImage].url} alt={images[selectedImage].altText || product.name} />
                        ) : (
                            <div className="placeholder-image" style={{ width: '100%', height: '100%' }}>
                                <Package size={80} />
                            </div>
                        )}
                    </div>
                    {images.length > 1 && (
                        <div className="product-gallery-thumbs">
                            {images.map((img, i) => (
                                <button type="button"
                                    key={img.id}
                                    aria-label={`View image ${i + 1}`}
                                    aria-pressed={i === selectedImage}
                                    className={i === selectedImage ? 'active' : ''}
                                    onClick={() => setSelectedImage(i)}
                                ><img src={img.url} alt={img.altText || ''} /></button>
                            ))}
                        </div>
                    )}
                </div>

                {/* Info */}
                <div className="product-info">
                    <span className="product-card-category" style={{ marginBottom: 8 }}>{product.categoryName}</span>
                    <h1>{product.name}</h1>

                    <div style={{ display: 'flex', alignItems: 'center', gap: 12, margin: '12px 0' }}>
                        <div className="stars">
                            {[1, 2, 3, 4, 5].map((s) => (
                                <Star key={s} size={16} className={`star ${s <= Math.round(product.averageRating) ? 'filled' : ''}`}
                                    fill={s <= Math.round(product.averageRating) ? 'currentColor' : 'none'} />
                            ))}
                        </div>
                        <span style={{ fontSize: 'var(--font-sm)', color: 'var(--text-muted)' }}>
                            {product.averageRating.toFixed(1)} ({product.reviewCount} reviews)
                        </span>
                    </div>

                    <div style={{ display: 'flex', alignItems: 'baseline', gap: 12, margin: '16px 0' }}>
                        <span style={{ fontSize: 'var(--font-3xl)', fontWeight: 800, color: 'var(--accent-light)' }}>
                            ${finalPrice.toFixed(2)}
                        </span>
                        {product.compareAtPrice && (
                            <span style={{ fontSize: 'var(--font-lg)', color: 'var(--text-muted)', textDecoration: 'line-through' }}>
                                ${product.compareAtPrice.toFixed(2)}
                            </span>
                        )}
                    </div>

                    <p style={{ color: 'var(--text-secondary)', lineHeight: 1.7, marginBottom: 24 }}>
                        {product.description || product.shortDescription}
                    </p>

                    {/* Variants */}
                    {activeVariants.length > 0 && (
                        <div style={{ marginBottom: 24 }}>
                            <label className="form-label" style={{ marginBottom: 8 }}>Options</label>
                            <div className="product-variants">
                                {activeVariants.map((v) => (
                                    <button
                                        key={v.id}
                                        className={`variant-option ${selectedVariant?.id === v.id ? 'active' : ''}`}
                                        onClick={() => setSelectedVariant(selectedVariant?.id === v.id ? null : v)}
                                    >
                                        {v.name}
                                        {v.color && <span style={{ display: 'inline-block', width: 12, height: 12, borderRadius: '50%', background: v.color, marginLeft: 6, verticalAlign: 'middle' }} />}
                                    </button>
                                ))}
                            </div>
                        </div>
                    )}

                    {/* Quantity & Add to cart */}
                    <div style={{ display: 'flex', gap: 16, alignItems: 'center', marginBottom: 24 }}>
                        <div className="quantity-selector">
                            <button aria-label="Decrease quantity" onClick={() => setQuantity(Math.max(1, quantity - 1))}>−</button>
                            <span>{quantity}</span>
                            <button aria-label="Increase quantity" onClick={() => setQuantity(quantity + 1)}>+</button>
                        </div>
                        <button className="btn btn-primary btn-lg w-full" onClick={handleAddToCart} disabled={adding}>
                            <ShoppingCart size={18} /> {adding ? 'Adding...' : 'Add to Cart'}
                        </button>
                    </div>

                    <div style={{ fontSize: 'var(--font-sm)', color: 'var(--text-muted)' }}>
                        <p>SKU: {product.sku}</p>
                        {product.stockQuantity > 0 ? (
                            <p style={{ color: 'var(--success)' }}>✓ In Stock ({product.stockQuantity} available)</p>
                        ) : (
                            <p style={{ color: 'var(--danger)' }}>✕ Out of Stock</p>
                        )}
                    </div>
                </div>
            </div>

            {/* Reviews */}
            <div style={{ marginTop: 48 }}>
                <h2 style={{ fontSize: 'var(--font-2xl)', fontWeight: 700, marginBottom: 24 }}>
                    Customer Reviews ({product.reviewCount})
                </h2>
                {reviews.length === 0 ? (
                    <div className="card" style={{ textAlign: 'center', padding: 40 }}>
                        <p style={{ color: 'var(--text-muted)' }}>No reviews yet. Be the first to review this product!</p>
                    </div>
                ) : (
                    <div className="card" style={{ padding: 0 }}>
                        {reviews.map((r) => (
                            <div key={r.id} className="review-card">
                                <div className="review-header">
                                    <div>
                                        <span className="review-author">{r.userName}</span>
                                        <div className="stars" style={{ marginTop: 4 }}>
                                            {[1, 2, 3, 4, 5].map((s) => (
                                                <Star key={s} size={12} className={`star ${s <= r.rating ? 'filled' : ''}`}
                                                    fill={s <= r.rating ? 'currentColor' : 'none'} />
                                            ))}
                                        </div>
                                    </div>
                                    <span className="review-date">{new Date(r.createdAt).toLocaleDateString()}</span>
                                </div>
                                {r.title && <h4 style={{ fontWeight: 600, marginBottom: 4 }}>{r.title}</h4>}
                                <p className="review-body">{r.comment}</p>
                            </div>
                        ))}
                    </div>
                )}
            </div>
        </div>
    );
}
