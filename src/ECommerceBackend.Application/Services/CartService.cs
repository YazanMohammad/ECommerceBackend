using ECommerceBackend.Application.Common;
using ECommerceBackend.Application.DTOs.Cart;
using ECommerceBackend.Application.Interfaces;
using ECommerceBackend.Domain.Entities;
using ECommerceBackend.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ECommerceBackend.Application.Services;

public class CartService : ICartService
{
    private readonly IUnitOfWork _unitOfWork;

    public CartService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<CartDto> GetCartAsync(string userId)
    {
        var cart = await GetOrCreateCartAsync(userId);
        return MapCartToDto(cart);
    }

    public async Task<CartDto> AddToCartAsync(string userId, AddToCartDto dto)
    {
        if (dto.Quantity <= 0)
            throw new BadRequestException("Quantity must be greater than zero.");

        var cart = await FindCartAsync(userId) ?? new Cart { UserId = userId };
        foreach (var line in cart.Items)
            ValidateProduct(line.Product);

        var product = await _unitOfWork.Repository<Product>().GetByIdAsync(dto.ProductId)
            ?? throw new NotFoundException(nameof(Product), dto.ProductId);

        ValidateProduct(product);

        var variant = dto.ProductVariantId.HasValue
            ? await _unitOfWork.Repository<ProductVariant>().GetByIdAsync(dto.ProductVariantId.Value)
            : null;
        ValidateVariant(product, dto.ProductVariantId, variant);
        ValidatePrice(product, variant);

        var existingItem = cart.Items.FirstOrDefault(i =>
            i.ProductId == dto.ProductId && i.ProductVariantId == dto.ProductVariantId);

        var requestedQuantity = (long)(existingItem?.Quantity ?? 0) + dto.Quantity;
        ValidateQuantityTotal(cart.Items, requestedQuantity, existingItem);
        ValidateProductStock(cart.Items, product, requestedQuantity, existingItem);
        ValidateVariantStock(cart.Items, variant, requestedQuantity, existingItem);

        if (existingItem != null)
        {
            if ((long)existingItem.Quantity + dto.Quantity > int.MaxValue)
                throw new BadRequestException("Requested quantity is too large.");
            existingItem.Quantity += dto.Quantity;
        }
        else
        {
            cart.Items.Add(new CartItem
            {
                ProductId = dto.ProductId,
                ProductVariantId = dto.ProductVariantId,
                Quantity = dto.Quantity
            });
        }

        if (cart.Id == 0)
            await _unitOfWork.Repository<Cart>().AddAsync(cart);
        await _unitOfWork.SaveChangesAsync();

        // Reload to get product data
        cart = await GetOrCreateCartAsync(userId);
        return MapCartToDto(cart);
    }

    public async Task<CartDto> UpdateCartItemAsync(string userId, int cartItemId, UpdateCartItemDto dto)
    {
        if (dto.Quantity < 0)
            throw new BadRequestException("Quantity cannot be negative.");

        var cart = await GetOrCreateCartAsync(userId);
        var item = cart.Items.FirstOrDefault(i => i.Id == cartItemId)
            ?? throw new NotFoundException(nameof(CartItem), cartItemId);

        if (dto.Quantity == 0)
        {
            cart.Items.Remove(item);
        }
        else
        {
            foreach (var line in cart.Items)
                ValidateProduct(line.Product);
            ValidateVariant(item.Product, item.ProductVariantId, item.ProductVariant);
            ValidatePrice(item.Product, item.ProductVariant);
            ValidateQuantityTotal(cart.Items, dto.Quantity, item);
            ValidateProductStock(cart.Items, item.Product, dto.Quantity, item);
            ValidateVariantStock(cart.Items, item.ProductVariant, dto.Quantity, item);
            item.Quantity = dto.Quantity;
        }

        await _unitOfWork.SaveChangesAsync();

        cart = await GetOrCreateCartAsync(userId);
        return MapCartToDto(cart);
    }

    public async Task<CartDto> RemoveFromCartAsync(string userId, int cartItemId)
    {
        var cart = await GetOrCreateCartAsync(userId);
        var item = cart.Items.FirstOrDefault(i => i.Id == cartItemId)
            ?? throw new NotFoundException(nameof(CartItem), cartItemId);

        cart.Items.Remove(item);
        await _unitOfWork.SaveChangesAsync();

        cart = await GetOrCreateCartAsync(userId);
        return MapCartToDto(cart);
    }

    public async Task ClearCartAsync(string userId)
    {
        var cart = await GetOrCreateCartAsync(userId);
        cart.Items.Clear();
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<Cart> GetOrCreateCartAsync(string userId)
    {
        var cart = await FindCartAsync(userId);

        if (cart == null)
        {
            cart = new Cart { UserId = userId };
            await _unitOfWork.Repository<Cart>().AddAsync(cart);
            await _unitOfWork.SaveChangesAsync();
        }

        return cart;
    }

    private async Task<Cart?> FindCartAsync(string userId)
    {
        var cart = await _unitOfWork.Repository<Cart>().Query()
            .Include(c => c.Items).ThenInclude(ci => ci.ProductVariant)
            .FirstOrDefaultAsync(c => c.UserId == userId);
        if (cart != null)
        {
            // Keep orphaned lines visible so they can be rejected or explicitly removed.
            var productIds = cart.Items.Select(i => i.ProductId).Distinct().ToArray();
            await _unitOfWork.Repository<Product>().Query().Include(p => p.Images)
                .Where(p => productIds.Contains(p.Id)).LoadAsync();
        }
        return cart;
    }

    internal static void ValidateProduct(Product? product)
    {
        if (product == null || !product.IsActive)
            throw new BadRequestException("Product is unavailable.");
    }

    internal static void ValidateVariant(Product product, int? variantId, ProductVariant? variant)
    {
        if (variantId.HasValue && (variant == null || !variant.IsActive || variant.ProductId != product.Id))
            throw new BadRequestException("Product variant is unavailable or does not belong to the product.");
    }

    internal static void ValidatePrice(Product product, ProductVariant? variant)
    {
        if (product.Price + (variant?.PriceAdjustment ?? 0) <= 0)
            throw new BadRequestException("Product price must be greater than zero.");
    }

    private static void ValidateQuantityTotal(IEnumerable<CartItem> items, long quantity, CartItem? replacedItem)
    {
        if (items.Where(i => i != replacedItem).Sum(i => (long)i.Quantity) + quantity > int.MaxValue)
            throw new BadRequestException("Requested quantity is too large.");
    }

    private static void ValidateProductStock(IEnumerable<CartItem> items, Product product, long quantity, CartItem? replacedItem)
    {
        var productQuantity = items.Where(i => i != replacedItem && i.ProductId == product.Id)
            .Sum(i => (long)i.Quantity) + quantity;
        if (product.TrackInventory && productQuantity > product.StockQuantity)
            throw new BadRequestException($"Insufficient stock for {product.Name}.");
    }

    private static void ValidateVariantStock(IEnumerable<CartItem> items, ProductVariant? variant, long quantity, CartItem? replacedItem)
    {
        if (variant == null) return;
        var variantQuantity = items.Where(i => i != replacedItem && i.ProductVariantId == variant.Id)
            .Sum(i => (long)i.Quantity) + quantity;
        if (variantQuantity > variant.StockQuantity)
            throw new BadRequestException($"Insufficient stock for variant {variant.Name}.");
    }

    private static CartDto MapCartToDto(Cart cart)
    {
        var items = cart.Items.Select(i =>
        {
            if (i.Product == null)
                throw new BadRequestException("Product is unavailable.");
            var price = i.Product.Price + (i.ProductVariant?.PriceAdjustment ?? 0);
            return new CartItemDto
            {
                Id = i.Id,
                ProductId = i.ProductId,
                ProductName = i.Product.Name,
                ProductImageUrl = i.Product.Images.FirstOrDefault(img => img.IsPrimary)?.Url
                    ?? i.Product.Images.FirstOrDefault()?.Url,
                ProductPrice = i.Product.Price,
                ProductVariantId = i.ProductVariantId,
                VariantName = i.ProductVariant?.Name,
                PriceAdjustment = i.ProductVariant?.PriceAdjustment,
                Quantity = i.Quantity,
                TotalPrice = price * i.Quantity
            };
        }).ToList();

        return new CartDto
        {
            Id = cart.Id,
            Items = items,
            SubTotal = items.Sum(i => i.TotalPrice),
            ItemCount = items.Sum(i => i.Quantity)
        };
    }
}
