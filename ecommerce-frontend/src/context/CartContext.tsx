import { createContext, useContext, useState, useEffect, useCallback, type ReactNode } from 'react';
import { cartApi } from '../api/cart';
import { useAuth } from './AuthContext';
import type { CartDto, AddToCartDto } from '../types';

interface CartContextType {
    cart: CartDto | null;
    isLoading: boolean;
    addToCart: (dto: AddToCartDto) => Promise<void>;
    updateItem: (cartItemId: number, quantity: number) => Promise<void>;
    removeItem: (cartItemId: number) => Promise<void>;
    clearCart: () => Promise<void>;
    refresh: () => Promise<void>;
    itemCount: number;
}

const CartContext = createContext<CartContextType | undefined>(undefined);

export function CartProvider({ children }: { children: ReactNode }) {
    const { user } = useAuth();
    const [cart, setCart] = useState<CartDto | null>(null);
    const [isLoading, setIsLoading] = useState(false);

    const refresh = useCallback(async () => {
        if (!user) { setCart(null); return; }
        setIsLoading(true);
        try {
            const res = await cartApi.get();
            if (res.success && res.data) setCart(res.data);
        } catch { /* ignore if not logged in */ }
        finally { setIsLoading(false); }
    }, [user]);

    useEffect(() => { refresh(); }, [refresh]);

    const addToCart = async (dto: AddToCartDto) => {
        const res = await cartApi.addItem(dto);
        if (res.success && res.data) setCart(res.data);
    };

    const updateItem = async (cartItemId: number, quantity: number) => {
        const res = await cartApi.updateItem(cartItemId, { quantity });
        if (res.success && res.data) setCart(res.data);
    };

    const removeItem = async (cartItemId: number) => {
        const res = await cartApi.removeItem(cartItemId);
        if (res.success && res.data) setCart(res.data);
    };

    const clearCart = async () => {
        await cartApi.clear();
        setCart(null);
    };

    return (
        <CartContext.Provider value={{
            cart, isLoading, addToCart, updateItem, removeItem, clearCart, refresh,
            itemCount: cart?.itemCount ?? 0,
        }}>
            {children}
        </CartContext.Provider>
    );
}

export function useCart() {
    const ctx = useContext(CartContext);
    if (!ctx) throw new Error('useCart must be used within CartProvider');
    return ctx;
}
