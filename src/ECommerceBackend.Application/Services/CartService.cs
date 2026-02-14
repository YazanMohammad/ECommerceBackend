using AutoMapper;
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
        var cart = await GetOrCreateCartAsync(userId);

        var product = await _unitOfWork.Repository<Product>().GetByIdAsync(dto.ProductId)
            ?? throw new NotFoundException(nameof(Product), dto.ProductId);

        var existingItem = cart.Items.FirstOrDefault(i =>
            i.ProductId == dto.ProductId && i.ProductVariantId == dto.ProductVariantId);

        if (existingItem != null)
        {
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

        await _unitOfWork.SaveChangesAsync();

        // Reload to get product data
        cart = await GetOrCreateCartAsync(userId);
        return MapCartToDto(cart);
    }

    public async Task<CartDto> UpdateCartItemAsync(string userId, int cartItemId, UpdateCartItemDto dto)
    {
        var cart = await GetOrCreateCartAsync(userId);
        var item = cart.Items.FirstOrDefault(i => i.Id == cartItemId)
            ?? throw new NotFoundException(nameof(CartItem), cartItemId);

        if (dto.Quantity <= 0)
        {
            cart.Items.Remove(item);
        }
        else
        {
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
        var cart = await _unitOfWork.Repository<Cart>().Query()
            .Include(c => c.Items).ThenInclude(ci => ci.Product).ThenInclude(p => p.Images)
            .Include(c => c.Items).ThenInclude(ci => ci.ProductVariant)
            .FirstOrDefaultAsync(c => c.UserId == userId);

        if (cart == null)
        {
            cart = new Cart { UserId = userId };
            await _unitOfWork.Repository<Cart>().AddAsync(cart);
            await _unitOfWork.SaveChangesAsync();
        }

        return cart;
    }

    private static CartDto MapCartToDto(Cart cart)
    {
        var items = cart.Items.Select(i =>
        {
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
