import { Navigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';

interface Props {
    children: React.ReactNode;
    requireAdmin?: boolean;
}

export default function ProtectedRoute({ children, requireAdmin }: Props) {
    const { user, isLoading, isAdmin } = useAuth();

    if (isLoading) return <div className="loading-page"><div className="spinner" /></div>;
    if (!user) return <Navigate to="/login" replace />;
    if (requireAdmin && !isAdmin) return <Navigate to="/" replace />;

    return <>{children}</>;
}
