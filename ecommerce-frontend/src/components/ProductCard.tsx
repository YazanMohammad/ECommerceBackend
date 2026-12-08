import { Link } from 'react-router-dom';
import { Star, Package } from 'lucide-react';
import type { ProductDto } from '../types';

export default function ProductCard({ product }: { product: ProductDto }) {
    const discount = product.compareAtPrice
        ? Math.round((1 - product.price / product.compareAtPrice) * 100)
        : 0;

    return (
        <Link to={`/products/${product.slug}`} className="product-card">
            <div className="product-card-image">
                {product.primaryImageUrl ? (
                    <img src={product.primaryImageUrl} alt={product.name} loading="lazy" decoding="async" />
                ) : (
                    <div className="placeholder-image" style={{ width: '100%', height: '100%' }}>
                        <Package size={48} />
                    </div>
                )}
                {discount > 0 && (
                    <div className="product-card-badge">
                        <span className="badge badge-danger">-{discount}%</span>
                    </div>
                )}
            </div>
            <div className="product-card-body">
                <span className="product-card-category">{product.categoryName}</span>
                <h3 className="product-card-name">{product.name}</h3>
                {product.shortDescription && (
                    <p style={{ fontSize: 'var(--font-xs)', color: 'var(--text-muted)', marginBottom: 8 }}>
                        {product.shortDescription.substring(0, 80)}{product.shortDescription.length > 80 ? '...' : ''}
                    </p>
                )}
                <div className="product-card-price">
                    <span className="current">${product.price.toFixed(2)}</span>
                    {product.compareAtPrice && (
                        <span className="compare">${product.compareAtPrice.toFixed(2)}</span>
                    )}
                </div>
                <div className="product-card-rating">
                    <Star size={12} fill={product.averageRating > 0 ? 'currentColor' : 'none'} />
                    <span>{product.averageRating.toFixed(1)}</span>
                    <span>({product.reviewCount})</span>
                </div>
            </div>
        </Link>
    );
}
