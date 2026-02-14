interface PaginationProps {
    page: number;
    totalPages: number;
    onPageChange: (page: number) => void;
}

export default function Pagination({ page, totalPages, onPageChange }: PaginationProps) {
    if (totalPages <= 1) return null;

    const pages: (number | string)[] = [];
    for (let i = 1; i <= totalPages; i++) {
        if (i === 1 || i === totalPages || (i >= page - 1 && i <= page + 1)) {
            pages.push(i);
        } else if (pages[pages.length - 1] !== '...') {
            pages.push('...');
        }
    }

    return (
        <div className="pagination">
            <button disabled={page <= 1} onClick={() => onPageChange(page - 1)}>Previous</button>
            {pages.map((p, i) =>
                typeof p === 'number' ? (
                    <button key={i} className={p === page ? 'active' : ''} onClick={() => onPageChange(p)}>
                        {p}
                    </button>
                ) : (
                    <span key={i} style={{ padding: '8px 4px', color: 'var(--text-muted)' }}>…</span>
                )
            )}
            <button disabled={page >= totalPages} onClick={() => onPageChange(page + 1)}>Next</button>
        </div>
    );
}
