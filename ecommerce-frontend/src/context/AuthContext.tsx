import { createContext, useContext, useState, useEffect, type ReactNode } from 'react';
import { authApi } from '../api/auth';
import type { LoginDto, RegisterDto } from '../types';

interface AuthUser {
    email: string;
    fullName: string;
    roles: string[];
}

interface AuthContextType {
    user: AuthUser | null;
    isLoading: boolean;
    isAdmin: boolean;
    login: (dto: LoginDto) => Promise<void>;
    register: (dto: RegisterDto) => Promise<void>;
    logout: () => void;
}

const AuthContext = createContext<AuthContextType | undefined>(undefined);

export function AuthProvider({ children }: { children: ReactNode }) {
    const [user, setUser] = useState<AuthUser | null>(null);
    const [isLoading, setIsLoading] = useState(true);

    useEffect(() => {
        const stored = localStorage.getItem('user');
        if (stored) {
            try { setUser(JSON.parse(stored)); } catch { /* ignore */ }
        }
        setIsLoading(false);
    }, []);

    const login = async (dto: LoginDto) => {
        const res = await authApi.login(dto);
        if (res.success && res.data) {
            localStorage.setItem('accessToken', res.data.accessToken);
            localStorage.setItem('refreshToken', res.data.refreshToken);
            const u: AuthUser = { email: res.data.email, fullName: res.data.fullName, roles: res.data.roles };
            localStorage.setItem('user', JSON.stringify(u));
            setUser(u);
        } else {
            throw new Error(res.message || 'Login failed');
        }
    };

    const register = async (dto: RegisterDto) => {
        const res = await authApi.register(dto);
        if (res.success && res.data) {
            localStorage.setItem('accessToken', res.data.accessToken);
            localStorage.setItem('refreshToken', res.data.refreshToken);
            const u: AuthUser = { email: res.data.email, fullName: res.data.fullName, roles: res.data.roles };
            localStorage.setItem('user', JSON.stringify(u));
            setUser(u);
        } else {
            throw new Error(res.message || 'Registration failed');
        }
    };

    const logout = () => {
        authApi.revoke().catch(() => { });
        localStorage.removeItem('accessToken');
        localStorage.removeItem('refreshToken');
        localStorage.removeItem('user');
        setUser(null);
    };

    const isAdmin = user?.roles?.includes('Admin') ?? false;

    return (
        <AuthContext.Provider value={{ user, isLoading, isAdmin, login, register, logout }}>
            {children}
        </AuthContext.Provider>
    );
}

export function useAuth() {
    const ctx = useContext(AuthContext);
    if (!ctx) throw new Error('useAuth must be used within AuthProvider');
    return ctx;
}
