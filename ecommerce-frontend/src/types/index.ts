// ── API Response Wrapper ──
export interface ApiResponse<T> {
    success: boolean;
    message?: string;
    data?: T;
    errors?: string[];
}

export interface PagedResult<T> {
    items: T[];
    totalCount: number;
    page: number;
    pageSize: number;
    totalPages: number;
    hasPrevious: boolean;
    hasNext: boolean;
}

export interface QueryParameters {
    page?: number;
    pageSize?: number;
    sortBy?: string;
    sortDescending?: boolean;
    search?: string;
}

// ── Auth ──
export interface LoginDto {
    email: string;
    password: string;
}

export interface RegisterDto {
    firstName: string;
    lastName: string;
    email: string;
    password: string;
    confirmPassword: string;
}

export interface AuthResponseDto {
    accessToken: string;
    refreshToken: string;
    expiresAt: string;
    email: string;
    fullName: string;
    roles: string[];
}

export interface RefreshTokenDto {
    accessToken: string;
    refreshToken: string;
}

// ── Products ──
export interface ProductDto {
    id: number;
    name: string;
    slug: string;
    shortDescription?: string;
    price: number;
    compareAtPrice?: number;
    stockQuantity: number;
    isActive: boolean;
    isFeatured: boolean;
    categoryName: string;
    categoryId: number;
    primaryImageUrl?: string;
    averageRating: number;
    reviewCount: number;
    createdAt: string;
    sku: string;
    orderDate?: string;
}

export interface ProductDetailDto extends ProductDto {
    description?: string;
    sku: string;
    costPrice?: number;
    lowStockThreshold: number;
    trackInventory: boolean;
    weight: number;
    metaTitle?: string;
    metaDescription?: string;
    images: ProductImageDto[];
    variants: ProductVariantDto[];
}

export interface ProductImageDto {
    id: number;
    url: string;
    altText?: string;
    displayOrder: number;
    isPrimary: boolean;
}

export interface ProductVariantDto {
    id: number;
    name: string;
    sku: string;
    priceAdjustment?: number;
    stockQuantity: number;
    color?: string;
    size?: string;
    isActive: boolean;
}

export interface ProductQueryParameters extends QueryParameters {
    categoryId?: number;
    isFeatured?: boolean;
    isActive?: boolean;
    minPrice?: number;
    maxPrice?: number;
}

export interface CreateProductDto {
    name: string;
    slug: string;
    shortDescription?: string;
    description?: string;
    sku: string;
    price: number;
    compareAtPrice?: number;
    costPrice?: number;
    stockQuantity: number;
    lowStockThreshold?: number;
    trackInventory?: boolean;
    isActive?: boolean;
    isFeatured?: boolean;
    weight?: number;
    metaTitle?: string;
    metaDescription?: string;
    categoryId: number;
    images: CreateProductImageDto[];
    variants: CreateProductVariantDto[];
}

export interface CreateProductImageDto {
    url: string;
    altText?: string;
    displayOrder: number;
    isPrimary: boolean;
}

export interface CreateProductVariantDto {
    name: string;
    sku: string;
    priceAdjustment?: number;
    stockQuantity: number;
    color?: string;
    size?: string;
    isActive?: boolean;
}

// ── Categories ──
export interface CategoryDto {
    id: number;
    name: string;
    slug: string;
    description?: string;
    imageUrl?: string;
    displayOrder: number;
    isActive: boolean;
    parentCategoryId?: number;
    parentCategoryName?: string;
    productCount: number;
}

export interface CategoryTreeDto extends CategoryDto {
    subCategories: CategoryTreeDto[];
}

export interface CreateCategoryDto {
    name: string;
    slug: string;
    description?: string;
    imageUrl?: string;
    displayOrder?: number;
    isActive?: boolean;
    parentCategoryId?: number;
}

// ── Cart ──
export interface CartDto {
    id: number;
    items: CartItemDto[];
    subTotal: number;
    itemCount: number;
}

export interface CartItemDto {
    id: number;
    productId: number;
    productName: string;
    productImageUrl?: string;
    productPrice: number;
    productVariantId?: number;
    variantName?: string;
    priceAdjustment?: number;
    quantity: number;
    totalPrice: number;
}

export interface AddToCartDto {
    productId: number;
    productVariantId?: number;
    quantity: number;
}

export interface UpdateCartItemDto {
    quantity: number;
}

// ── Orders ──
export enum OrderStatus {
    Pending = 0,
    Confirmed = 1,
    Processing = 2,
    Shipped = 3,
    Delivered = 4,
    Cancelled = 5,
    Refunded = 6,
}

export enum PaymentMethod {
    CreditCard = 0,
    DebitCard = 1,
    PayPal = 2,
    BankTransfer = 3,
    CashOnDelivery = 4,
}

export enum PaymentStatus {
    Pending = 0,
    Completed = 1,
    Failed = 2,
    Refunded = 3,
}

export interface OrderDto {
    id: number;
    orderNumber: string;
    orderDate: string;
    status: OrderStatus;
    totalAmount: number;
    itemCount: number;
    customerName: string;
    createdAt: string;
}

export interface OrderDetailDto extends OrderDto {
    subTotal: number;
    shippingCost: number;
    taxAmount: number;
    discountAmount: number;
    notes?: string;
    trackingNumber?: string;
    couponCode?: string;
    customerEmail: string;
    shippingAddress: AddressDto;
    billingAddress?: AddressDto;
    items: OrderItemDto[];
    payment?: PaymentDto;
}

export interface OrderItemDto {
    id: number;
    productName: string;
    productImageUrl?: string;
    variantName?: string;
    quantity: number;
    unitPrice: number;
    totalPrice: number;
    productId: number;
}

export interface PaymentDto {
    paymentMethod: PaymentMethod;
    method?: PaymentMethod;
    status: PaymentStatus;
    amount: number;
    transactionId?: string;
}

export interface CreateOrderDto {
    shippingAddressId: number;
    billingAddressId?: number;
    notes?: string;
    couponCode?: string;
    paymentMethod: PaymentMethod;
}

export interface UpdateOrderStatusDto {
    status: OrderStatus;
    trackingNumber?: string;
}

// ── Addresses ──
export interface AddressDto {
    id: number;
    fullName: string;
    phone: string;
    addressLine1: string;
    addressLine2?: string;
    city: string;
    state: string;
    postalCode: string;
    country: string;
    isDefault: boolean;
}

export interface CreateAddressDto {
    fullName: string;
    phone: string;
    addressLine1: string;
    addressLine2?: string;
    city: string;
    state: string;
    postalCode: string;
    country: string;
    isDefault: boolean;
}

// ── Reviews ──
export interface ReviewDto {
    id: number;
    rating: number;
    title?: string;
    comment?: string;
    isApproved: boolean;
    userName: string;
    productId: number;
    productName: string;
    createdAt: string;
}

export interface CreateReviewDto {
    productId: number;
    rating: number;
    title?: string;
    comment?: string;
}

// ── Coupons ──
export enum DiscountType {
    Percentage = 0,
    FixedAmount = 1,
    FreeShipping = 2,
}

export interface CouponDto {
    id: number;
    code: string;
    description?: string;
    discountType: DiscountType;
    discountValue: number;
    minimumOrderAmount?: number;
    maximumDiscountAmount?: number;
    maximumDiscount?: number;
    startDate: string;
    endDate: string;
    usageLimit?: number;
    timesUsed: number;
    isActive: boolean;
}

export interface CreateCouponDto {
    code: string;
    description?: string;
    discountType: DiscountType;
    discountValue: number;
    minimumOrderAmount?: number;
    maximumDiscountAmount?: number;
    maximumDiscount?: number;
    startDate: string;
    endDate: string;
    usageLimit?: number;
    isActive?: boolean;
}

export interface ValidateCouponDto {
    code: string;
    orderTotal: number;
}

export interface CouponValidationResult {
    isValid: boolean;
    message?: string;
    discountAmount: number;
}

// ── Banners ──
export interface BannerDto {
    id: number;
    title: string;
    subtitle?: string;
    imageUrl: string;
    linkUrl?: string;
    displayOrder: number;
    isActive: boolean;
    position: string;
    startDate?: string;
    endDate?: string;
}

export interface CreateBannerDto {
    title: string;
    subtitle?: string;
    imageUrl: string;
    linkUrl?: string;
    displayOrder: number;
    isActive?: boolean;
    position?: string;
    startDate?: string;
    endDate?: string;
}

// ── Users ──
export interface UserDto {
    id: string;
    firstName: string;
    lastName: string;
    fullName: string;
    email: string;
    isActive: boolean;
    createdAt: string;
    lastLoginAt?: string;
    roles: string[];
    orderCount: number;
}

export interface UpdateUserRoleDto {
    role?: string;
    roles?: string[];
}

export interface UpdateUserStatusDto {
    isActive: boolean;
}

// ── Dashboard ──
export interface DashboardStatsDto {
    totalRevenue: number;
    totalOrders: number;
    totalCustomers: number;
    totalProducts: number;
    pendingOrders: number;
    lowStockProducts: number;
    revenueToday: number;
    ordersToday: number;
}

export interface RevenueChartDto {
    period: string;
    revenue: number;
    labels?: string[];
    values?: number[];
}

export interface TopProductDto {
    productId: number;
    productName: string;
    totalSold: number;
    totalRevenue: number;
}

export interface OrdersByStatusDto {
    status: number;
    count: number;
}

export interface OrderStatusCountDto {
    status: string;
    count: number;
}

export interface RecentOrderDto {
    id: number;
    orderNumber: string;
    customerName: string;
    totalAmount: number;
    status: number;
    createdAt: string;
}

// ── Settings ──
export interface SiteSettingDto {
    id: number;
    key: string;
    value: string;
    displayName?: string;
    description?: string;
    group: string;
    valueType: string;
    isPublic: boolean;
}

export interface UpdateSettingDto {
    key: string;
    value: string;
}

export interface UpdateSettingsBatchDto {
    settings: UpdateSettingDto[];
}
