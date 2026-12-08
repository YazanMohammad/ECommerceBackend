import { useEffect, useState } from 'react';
import { Star, Check, Trash2 } from 'lucide-react';
import toast from 'react-hot-toast';
import { reviewsApi } from '../../api/reviews';
import Pagination from '../../components/Pagination';
import type { ReviewDto } from '../../types';

export default function AdminReviews() {
    const [reviews, setReviews] = useState<ReviewDto[]>([]);
    const [page, setPage] = useState(1);
    const [totalPages, setTotalPages] = useState(1);
    const [loading, setLoading] = useState(true);
    const [tab, setTab] = useState<'all' | 'pending' | 'approved'>('all');

    const load = () => {
        setLoading(true);
        const isApproved = tab === 'pending' ? false : tab === 'approved' ? true : undefined;
        reviewsApi.getAll({ page, pageSize: 10, isApproved }).then((res) => {
            setReviews(res.data?.items ?? []);
            setTotalPages(res.data?.totalPages ?? 1);
        }).catch(() => { }).finally(() => setLoading(false));
    };
    useEffect(load, [page, tab]);

    const approve = async (id: number) => {
        try { await reviewsApi.approve(id); toast.success('Approved'); load(); }
        catch { toast.error('Failed'); }
    };

    const remove = async (id: number) => {
        if (!confirm('Delete review?')) return;
        try { await reviewsApi.delete(id); toast.success('Deleted'); load(); }
        catch { toast.error('Failed'); }
    };

    return (
        <div className="fade-in">
            <div className="admin-header"><h1>Reviews</h1></div>
            <div className="tabs">
                {(['all', 'pending', 'approved'] as const).map((t) => (
                    <button key={t} className={`tab ${tab === t ? 'active' : ''}`} onClick={() => { setTab(t); setPage(1); }}>
                        {t.charAt(0).toUpperCase() + t.slice(1)}
                    </button>
                ))}
            </div>
            {loading ? <div className="loading-page"><div className="spinner" /></div> : (
                <>
                    <div className="table-container" tabIndex={0} role="region" aria-label="Reviews table">
                        <table>
                            <thead><tr><th>Product</th><th>User</th><th>Rating</th><th>Comment</th><th>Status</th><th></th></tr></thead>
                            <tbody>
                                {reviews.map((r) => (
                                    <tr key={r.id}>
                                        <td style={{ fontWeight: 600 }}>{r.productName}</td>
                                        <td>{r.userName}</td>
                                        <td>
                                            <div className="stars">
                                                {[1, 2, 3, 4, 5].map((s) => <Star key={s} size={12} className={`star ${s <= r.rating ? 'filled' : ''}`} fill={s <= r.rating ? 'currentColor' : 'none'} />)}
                                            </div>
                                        </td>
                                        <td style={{ maxWidth: 250, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>{r.comment}</td>
                                        <td><span className={`badge ${r.isApproved ? 'badge-success' : 'badge-warning'}`}>{r.isApproved ? 'Approved' : 'Pending'}</span></td>
                                        <td>
                                            <div className="flex gap-sm">
                                                {!r.isApproved && <button className="btn btn-ghost btn-sm" onClick={() => approve(r.id)}><Check size={14} /> Approve</button>}
                                                <button aria-label={`Delete review by ${r.userName}`} className="btn btn-ghost btn-sm" onClick={() => remove(r.id)}><Trash2 size={14} color="var(--danger)" /></button>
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
