using AutoMapper;
using ECommerceBackend.Application.Common;
using ECommerceBackend.Application.DTOs.Orders;
using ECommerceBackend.Application.Interfaces;
using ECommerceBackend.Domain.Entities;
using ECommerceBackend.Domain.Enums;
using ECommerceBackend.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ECommerceBackend.Application.Services;

public class OrderService : IOrderService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ICouponService _couponService;

    public OrderService(IUnitOfWork unitOfWork, IMapper mapper, ICouponService couponService)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _couponService = couponService;
    }

    public async Task<PagedResult<OrderDto>> GetOrdersAsync(QueryParameters parameters, string? userId = null)
    {
        var query = _unitOfWork.Repository<Order>().Query()
            .Include(o => o.User)
            .Include(o => o.Items)
            .AsQueryable();

        if (!string.IsNullOrEmpty(userId))
            query = query.Where(o => o.UserId == userId);

        if (!string.IsNullOrWhiteSpace(parameters.Search))
            query = query.Where(o => o.OrderNumber.Contains(parameters.Search));

        query = parameters.SortBy?.ToLower() switch
        {
            "total" => parameters.SortDescending ? query.OrderByDescending(o => o.TotalAmount) : query.OrderBy(o => o.TotalAmount),
            "status" => parameters.SortDescending ? query.OrderByDescending(o => o.Status) : query.OrderBy(o => o.Status),
            _ => query.OrderByDescending(o => o.CreatedAt)
        };

        var totalCount = await query.CountAsync();
        var items = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync();

        return new PagedResult<OrderDto>
        {
            Items = _mapper.Map<List<OrderDto>>(items),
            TotalCount = totalCount,
            Page = parameters.Page,
            PageSize = parameters.PageSize
        };
    }

    public async Task<OrderDetailDto?> GetOrderByIdAsync(int id, string? userId = null)
    {
        var query = _unitOfWork.Repository<Order>().Query()
            .Include(o => o.User)
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .Include(o => o.ShippingAddress)
            .Include(o => o.BillingAddress)
            .Include(o => o.Payment)
            .Include(o => o.Coupon)
            .AsQueryable();

        if (!string.IsNullOrEmpty(userId))
            query = query.Where(o => o.UserId == userId);

        var order = await query.FirstOrDefaultAsync(o => o.Id == id);
        return order == null ? null : _mapper.Map<OrderDetailDto>(order);
    }

    public Task<OrderDto> CreateOrderAsync(CreateOrderDto dto, string userId) =>
        _unitOfWork.ExecuteSerializableAsync(() => CreateOrderCoreAsync(dto, userId));

    private async Task<OrderDto> CreateOrderCoreAsync(CreateOrderDto dto, string userId)
    {
        if (dto.PaymentMethod != PaymentMethod.CashOnDelivery)
            throw new BadRequestException("No payment provider is configured. Checkout supports manual/demo cash on delivery only.");

        if (!await _unitOfWork.Repository<Address>().Query()
            .AnyAsync(a => a.Id == dto.ShippingAddressId && a.UserId == userId))
            throw new BadRequestException("Shipping address must belong to the current user.");

        if (dto.BillingAddressId.HasValue && !await _unitOfWork.Repository<Address>().Query()
            .AnyAsync(a => a.Id == dto.BillingAddressId.Value && a.UserId == userId))
            throw new BadRequestException("Billing address must belong to the current user.");

        var cart = await _unitOfWork.Repository<Cart>().Query()
            .Include(c => c.Items).ThenInclude(ci => ci.ProductVariant)
            .FirstOrDefaultAsync(c => c.UserId == userId)
            ?? throw new BadRequestException("Cart is empty.");

        if (!cart.Items.Any())
            throw new BadRequestException("Cart is empty.");

        // Load products separately: a required-navigation join can hide orphaned cart lines.
        var productIds = cart.Items.Select(i => i.ProductId).Distinct().ToArray();
        var products = await _unitOfWork.Repository<Product>().Query()
            .Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id);

        // Validate every stored line before changing inventory or creating an order.
        foreach (var item in cart.Items)
        {
            if (!products.TryGetValue(item.ProductId, out var product))
                throw new BadRequestException("Product is unavailable.");
            CartService.ValidateProduct(product);
            CartService.ValidateVariant(product, item.ProductVariantId, item.ProductVariant);
            CartService.ValidatePrice(product, item.ProductVariant);
            if (item.Quantity <= 0)
                throw new BadRequestException("Quantity must be greater than zero.");
        }
        if (cart.Items.Sum(i => (long)i.Quantity) > int.MaxValue)
            throw new BadRequestException("Requested quantity is too large.");

        foreach (var group in cart.Items.GroupBy(i => i.ProductId))
        {
            var product = group.First().Product;
            if (product.TrackInventory && group.Sum(i => (long)i.Quantity) > product.StockQuantity)
                throw new BadRequestException($"Insufficient stock for {product.Name}.");
        }

        foreach (var group in cart.Items.Where(i => i.ProductVariantId.HasValue).GroupBy(i => i.ProductVariantId))
        {
            var variant = group.First().ProductVariant!;
            if (group.Sum(i => (long)i.Quantity) > variant.StockQuantity)
                throw new BadRequestException($"Insufficient stock for variant {variant.Name}.");
        }

        // Calculate totals
        var subTotal = cart.Items.Sum(i =>
        {
            var price = i.Product.Price + (i.ProductVariant?.PriceAdjustment ?? 0);
            return price * i.Quantity;
        });

        // Get tax and shipping settings
        var taxRateSetting = await _unitOfWork.Repository<SiteSetting>().Query()
            .FirstOrDefaultAsync(s => s.Key == "TaxRate");
        var shippingCostSetting = await _unitOfWork.Repository<SiteSetting>().Query()
            .FirstOrDefaultAsync(s => s.Key == "DefaultShippingCost");
        var freeShippingThresholdSetting = await _unitOfWork.Repository<SiteSetting>().Query()
            .FirstOrDefaultAsync(s => s.Key == "FreeShippingThreshold");

        var taxRate = decimal.TryParse(taxRateSetting?.Value, out var tr) ? tr / 100m : 0;
        var defaultShippingCost = decimal.TryParse(shippingCostSetting?.Value, out var sc) ? sc : 0;
        var freeShippingThreshold = decimal.TryParse(freeShippingThresholdSetting?.Value, out var fst) ? fst : decimal.MaxValue;

        var taxAmount = subTotal * taxRate;
        var shippingCost = subTotal >= freeShippingThreshold ? 0 : defaultShippingCost;
        var discountAmount = 0m;

        // Apply coupon
        Coupon? coupon = null;
        if (!string.IsNullOrWhiteSpace(dto.CouponCode))
        {
            var validation = await _couponService.ValidateCouponAsync(new DTOs.Coupons.ValidateCouponDto
            {
                Code = dto.CouponCode,
                OrderTotal = subTotal
            });

            if (validation.IsValid)
            {
                discountAmount = validation.DiscountAmount;
                coupon = await _unitOfWork.Repository<Coupon>().Query()
                    .FirstOrDefaultAsync(c => c.Code == dto.CouponCode);

                if (coupon != null && coupon.DiscountType == DiscountType.FreeShipping)
                    shippingCost = 0;
            }
        }

        var totalAmount = subTotal + taxAmount + shippingCost - discountAmount;
        if (totalAmount < 0) totalAmount = 0;

        var order = new Order
        {
            OrderNumber = $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..4].ToUpper()}",
            UserId = userId,
            SubTotal = subTotal,
            TaxAmount = taxAmount,
            ShippingCost = shippingCost,
            DiscountAmount = discountAmount,
            TotalAmount = totalAmount,
            ShippingAddressId = dto.ShippingAddressId,
            BillingAddressId = dto.BillingAddressId,
            Notes = dto.Notes,
            CouponId = coupon?.Id,
            Status = OrderStatus.Pending,
            Payment = new Payment
            {
                Method = dto.PaymentMethod,
                Amount = totalAmount,
                Status = PaymentStatus.Pending
            }
        };

        // Create order items (snapshot data)
        foreach (var cartItem in cart.Items)
        {
            var price = cartItem.Product.Price + (cartItem.ProductVariant?.PriceAdjustment ?? 0);
            order.Items.Add(new OrderItem
            {
                ProductId = cartItem.ProductId,
                ProductVariantId = cartItem.ProductVariantId,
                ProductName = cartItem.Product.Name,
                VariantName = cartItem.ProductVariant?.Name,
                Quantity = cartItem.Quantity,
                UnitPrice = price,
                TotalPrice = price * cartItem.Quantity
            });

            // Reduce stock
            if (cartItem.Product.TrackInventory)
                cartItem.Product.StockQuantity -= cartItem.Quantity;
            if (cartItem.ProductVariant != null)
                cartItem.ProductVariant.StockQuantity -= cartItem.Quantity;
        }

        // Update coupon usage
        if (coupon != null)
        {
            coupon.TimesUsed++;
            await _unitOfWork.Repository<Coupon>().UpdateAsync(coupon);
        }

        await _unitOfWork.Repository<Order>().AddAsync(order);

        // Clear cart
        cart.Items.Clear();

        await _unitOfWork.SaveChangesAsync();

        return _mapper.Map<OrderDto>(order);
    }

    public async Task<OrderDto> UpdateOrderStatusAsync(int id, UpdateOrderStatusDto dto)
    {
        var order = await _unitOfWork.Repository<Order>().Query()
            .Include(o => o.User)
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id)
            ?? throw new NotFoundException(nameof(Order), id);

        order.Status = dto.Status;
        if (!string.IsNullOrWhiteSpace(dto.TrackingNumber))
            order.TrackingNumber = dto.TrackingNumber;

        await _unitOfWork.Repository<Order>().UpdateAsync(order);
        await _unitOfWork.SaveChangesAsync();

        return _mapper.Map<OrderDto>(order);
    }
}
