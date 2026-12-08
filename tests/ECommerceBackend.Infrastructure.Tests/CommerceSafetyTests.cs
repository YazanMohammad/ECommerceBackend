using AutoMapper;
using ECommerceBackend.Application.Common;
using ECommerceBackend.Application.DTOs.Cart;
using ECommerceBackend.Application.DTOs.Orders;
using ECommerceBackend.Application.Mappings;
using ECommerceBackend.Application.Services;
using ECommerceBackend.Domain.Entities;
using ECommerceBackend.Domain.Enums;
using ECommerceBackend.Domain.Common;
using ECommerceBackend.Domain.Interfaces;
using ECommerceBackend.Infrastructure.Data;
using ECommerceBackend.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ECommerceBackend.Infrastructure.Tests;

public sealed class CommerceSafetyTests
{
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    public async Task Checkout_rejects_foreign_or_missing_addresses_before_mutation(bool shipping, bool missing)
    {
        using var f = await Fixture.CreateAsync();
        var request = f.Checkout();
        var invalidId = missing ? 98765 : f.ForeignAddress.Id;
        if (shipping) request.ShippingAddressId = invalidId;
        else request.BillingAddressId = invalidId;

        await Assert.ThrowsAsync<BadRequestException>(() => f.Orders.CreateOrderAsync(request, Fixture.UserId));
        await f.AssertUnchangedAsync();
    }

    [Theory]
    [InlineData(PaymentMethod.CreditCard)]
    [InlineData(PaymentMethod.DebitCard)]
    [InlineData(PaymentMethod.PayPal)]
    [InlineData(PaymentMethod.BankTransfer)]
    [InlineData((PaymentMethod)987)]
    public async Task Checkout_rejects_every_payment_except_manual_cash_on_delivery(PaymentMethod method)
    {
        using var f = await Fixture.CreateAsync();
        var request = f.Checkout();
        request.PaymentMethod = method;
        var error = await Assert.ThrowsAsync<BadRequestException>(() => f.Orders.CreateOrderAsync(request, Fixture.UserId));
        Assert.Contains("no payment provider", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("manual/demo", error.Message, StringComparison.OrdinalIgnoreCase);
        await f.AssertUnchangedAsync();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public async Task Add_rejects_nonpositive_quantity_before_creating_a_cart(int quantity)
    {
        using var f = await Fixture.CreateAsync();
        await Assert.ThrowsAsync<BadRequestException>(() => f.Carts.AddToCartAsync("new-customer", new AddToCartDto
        {
            ProductId = f.Product.Id, Quantity = quantity
        }));
        Assert.False(await f.Db.Carts.AnyAsync(c => c.UserId == "new-customer"));
        await f.AssertUnchangedAsync();
    }

    [Fact]
    public async Task Update_rejects_negative_quantity_without_removing_the_line()
    {
        using var f = await Fixture.CreateAsync();
        await Assert.ThrowsAsync<BadRequestException>(() => f.Carts.UpdateCartItemAsync(Fixture.UserId,
            f.Cart.Items.Single().Id, new UpdateCartItemDto { Quantity = -1 }));
        await f.AssertUnchangedAsync();
    }

    [Fact]
    public async Task Add_rejects_integer_overflow_without_changing_the_existing_quantity()
    {
        using var f = await Fixture.CreateAsync();
        f.Product.TrackInventory = false;
        await f.Db.SaveChangesAsync();
        await Assert.ThrowsAsync<BadRequestException>(() => f.Carts.AddToCartAsync(Fixture.UserId, new AddToCartDto
        {
            ProductId = f.Product.Id, ProductVariantId = f.Variant.Id, Quantity = int.MaxValue
        }));
        await f.AssertUnchangedAsync();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Cart_rejects_inactive_products_before_mutating_lines(bool update)
    {
        using var f = await Fixture.CreateAsync();
        f.Product.IsActive = false;
        await f.Db.SaveChangesAsync();
        await Assert.ThrowsAsync<BadRequestException>(() => update
            ? f.Carts.UpdateCartItemAsync(Fixture.UserId, f.Cart.Items.Single().Id, new UpdateCartItemDto { Quantity = 3 })
            : f.Carts.AddToCartAsync(Fixture.UserId, new AddToCartDto
            {
                ProductId = f.Product.Id, ProductVariantId = f.Variant.Id, Quantity = 1
            }));
        await f.AssertUnchangedAsync();
    }

    [Theory]
    [InlineData("inactive", false)]
    [InlineData("inactive", true)]
    [InlineData("missing", false)]
    [InlineData("missing", true)]
    [InlineData("foreign", false)]
    [InlineData("foreign", true)]
    public async Task Cart_rejects_unavailable_or_foreign_variants(string invalidity, bool update)
    {
        using var f = await Fixture.CreateAsync();
        var variantId = f.Variant.Id;
        if (invalidity == "inactive") f.Variant.IsActive = false;
        if (invalidity == "foreign")
            f.Variant.Product = new Product { Name = "Other", Slug = "other", SKU = "OTHER", Price = 10m };
        if (invalidity == "missing")
        {
            variantId = 98765;
            if (update)
            {
                f.Cart.Items.Single().ProductVariant = null;
                f.Cart.Items.Single().ProductVariantId = variantId;
            }
        }
        await f.Db.SaveChangesAsync();
        await Assert.ThrowsAsync<BadRequestException>(() => update
            ? f.Carts.UpdateCartItemAsync(Fixture.UserId, f.Cart.Items.Single().Id, new UpdateCartItemDto { Quantity = 3 })
            : f.Carts.AddToCartAsync(Fixture.UserId, new AddToCartDto
            {
                ProductId = f.Product.Id, ProductVariantId = variantId, Quantity = 1
            }));
        await f.AssertUnchangedAsync();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Cart_enforces_aggregate_product_stock_across_variant_and_base_lines(bool update)
    {
        using var f = await Fixture.CreateAsync();
        if (update)
        {
            f.Cart.Items.Add(new CartItem { Product = f.Product, Quantity = 8 });
            await f.Db.SaveChangesAsync();
        }
        await f.AssertRejectedAsync(() => update
            ? f.Carts.UpdateCartItemAsync(Fixture.UserId, f.Cart.Items.First().Id, new UpdateCartItemDto { Quantity = 3 })
            : f.Carts.AddToCartAsync(Fixture.UserId, new AddToCartDto { ProductId = f.Product.Id, Quantity = 9 }));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Cart_enforces_aggregate_variant_stock_even_with_duplicate_stored_lines(bool update)
    {
        using var f = await Fixture.CreateAsync();
        f.Variant.StockQuantity = 3;
        f.Cart.Items.Add(new CartItem { Product = f.Product, ProductVariant = f.Variant, Quantity = 1 });
        await f.Db.SaveChangesAsync();
        await f.AssertRejectedAsync(() => update
            ? f.Carts.UpdateCartItemAsync(Fixture.UserId, f.Cart.Items.First().Id, new UpdateCartItemDto { Quantity = 3 })
            : f.Carts.AddToCartAsync(Fixture.UserId, new AddToCartDto
            {
                ProductId = f.Product.Id, ProductVariantId = f.Variant.Id, Quantity = 2
            }));
    }

    [Theory]
    [InlineData(-10, false)]
    [InlineData(-10, true)]
    [InlineData(-11, false)]
    [InlineData(-11, true)]
    public async Task Cart_rejects_nonpositive_effective_prices(decimal adjustment, bool update)
    {
        using var f = await Fixture.CreateAsync();
        f.Variant.PriceAdjustment = adjustment;
        await f.Db.SaveChangesAsync();
        await f.AssertRejectedAsync(() => update
            ? f.Carts.UpdateCartItemAsync(Fixture.UserId, f.Cart.Items.Single().Id, new UpdateCartItemDto { Quantity = 3 })
            : f.Carts.AddToCartAsync(Fixture.UserId, new AddToCartDto
            {
                ProductId = f.Product.Id, ProductVariantId = f.Variant.Id, Quantity = 1
            }));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Cart_rejects_aggregate_quantity_overflow_before_mutation(bool update)
    {
        using var f = await Fixture.CreateAsync();
        f.Product.TrackInventory = false;
        var baseLine = new CartItem { Product = f.Product, Quantity = 1 };
        if (update) f.Cart.Items.Add(baseLine);
        await f.Db.SaveChangesAsync();
        await f.AssertRejectedAsync(() => update
            ? f.Carts.UpdateCartItemAsync(Fixture.UserId, baseLine.Id, new UpdateCartItemDto { Quantity = int.MaxValue })
            : f.Carts.AddToCartAsync(Fixture.UserId, new AddToCartDto { ProductId = f.Product.Id, Quantity = int.MaxValue }));
    }

    [Fact]
    public async Task Checkout_performs_all_repository_work_inside_the_serializable_callback()
    {
        using var f = await Fixture.CreateAsync();
        await f.Orders.CreateOrderAsync(f.Checkout(), Fixture.UserId);
        Assert.Equal(1, f.Boundary.Executions);
        Assert.Equal(0, f.Boundary.OutsideCalls);
        Assert.True(f.Boundary.InsideCalls > 0);
        Assert.Single(await f.Db.Orders.ToListAsync());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public async Task Checkout_rejects_nonpositive_stored_quantities_before_any_mutation(int quantity)
    {
        using var f = await Fixture.CreateAsync();
        f.Cart.Items.Single().Quantity = quantity;
        f.Cart.Items.Add(new CartItem { Product = f.Product, Quantity = 1 });
        await f.Db.SaveChangesAsync();
        await f.AssertRejectedAsync(() => f.Orders.CreateOrderAsync(f.Checkout(), Fixture.UserId));
    }

    [Fact]
    public async Task Checkout_rechecks_product_availability()
    {
        using var f = await Fixture.CreateAsync();
        f.Product.IsActive = false;
        await f.Db.SaveChangesAsync();
        await f.AssertRejectedAsync(() => f.Orders.CreateOrderAsync(f.Checkout(), Fixture.UserId));
    }

    [Theory]
    [InlineData("inactive")]
    [InlineData("missing")]
    [InlineData("foreign")]
    public async Task Checkout_rechecks_variant_availability_and_ownership(string invalidity)
    {
        using var f = await Fixture.CreateAsync();
        if (invalidity == "inactive") f.Variant.IsActive = false;
        if (invalidity == "foreign")
            f.Variant.Product = new Product { Name = "Other", Slug = "other", SKU = "OTHER", Price = 10m };
        if (invalidity == "missing")
        {
            f.Cart.Items.Single().ProductVariant = null;
            f.Cart.Items.Single().ProductVariantId = 98765;
        }
        await f.Db.SaveChangesAsync();
        await f.AssertRejectedAsync(() => f.Orders.CreateOrderAsync(f.Checkout(), Fixture.UserId));
    }

    [Theory]
    [InlineData(-10)]
    [InlineData(-11)]
    public async Task Checkout_rechecks_effective_price(decimal adjustment)
    {
        using var f = await Fixture.CreateAsync();
        f.Variant.PriceAdjustment = adjustment;
        await f.Db.SaveChangesAsync();
        await f.AssertRejectedAsync(() => f.Orders.CreateOrderAsync(f.Checkout(), Fixture.UserId));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Checkout_enforces_aggregate_product_stock_across_lines(bool anotherVariant)
    {
        using var f = await Fixture.CreateAsync();
        var variant = anotherVariant
            ? new ProductVariant { Name = "Red", SKU = "SAFE-RED", Product = f.Product, StockQuantity = 10 }
            : null;
        f.Cart.Items.Add(new CartItem { Product = f.Product, ProductVariant = variant, Quantity = 9 });
        await f.Db.SaveChangesAsync();
        await f.AssertRejectedAsync(() => f.Orders.CreateOrderAsync(f.Checkout(), Fixture.UserId));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Checkout_enforces_variant_stock_including_duplicate_lines(bool duplicate)
    {
        using var f = await Fixture.CreateAsync();
        f.Product.StockQuantity = 100;
        f.Variant.StockQuantity = duplicate ? 3 : 1;
        if (duplicate)
            f.Cart.Items.Add(new CartItem { Product = f.Product, ProductVariant = f.Variant, Quantity = 2 });
        await f.Db.SaveChangesAsync();
        await f.AssertRejectedAsync(() => f.Orders.CreateOrderAsync(f.Checkout(), Fixture.UserId));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Checkout_decrements_only_tracked_product_stock_and_each_selected_variant(bool trackInventory)
    {
        using var f = await Fixture.CreateAsync();
        f.Product.TrackInventory = trackInventory;
        f.Product.StockQuantity = trackInventory ? 10 : 0;
        f.Variant.PriceAdjustment = -2m;
        var red = new ProductVariant { Product = f.Product, Name = "Red", SKU = "SAFE-RED", StockQuantity = 7, PriceAdjustment = 3m };
        var unused = new ProductVariant { Product = f.Product, Name = "Unused", SKU = "SAFE-UNUSED", StockQuantity = 9 };
        f.Db.ProductVariants.Add(unused);
        f.Cart.Items.Add(new CartItem { Product = f.Product, ProductVariant = red, Quantity = 3 });
        f.Cart.Items.Add(new CartItem { Product = f.Product, Quantity = 1 });
        await f.Db.SaveChangesAsync();
        var productStock = f.Product.StockQuantity;
        f.Db.ChangeTracker.Clear();
        var result = await f.Orders.CreateOrderAsync(f.Checkout(), Fixture.UserId);
        f.Db.ChangeTracker.Clear();
        Assert.Equal(trackInventory ? productStock - (2 + 3 + 1) : productStock,
            (await f.Db.Products.SingleAsync()).StockQuantity);
        Assert.Equal(10 - 2, (await f.Db.ProductVariants.SingleAsync(v => v.Id == f.Variant.Id)).StockQuantity);
        Assert.Equal(7 - 3, (await f.Db.ProductVariants.SingleAsync(v => v.Id == red.Id)).StockQuantity);
        Assert.Equal(9, (await f.Db.ProductVariants.SingleAsync(v => v.Id == unused.Id)).StockQuantity);
        var order = await f.Db.Orders.Include(o => o.Items).Include(o => o.Payment).SingleAsync();
        Assert.Equal((10m - 2m) * 2 + (10m + 3m) * 3 + 10m, order.SubTotal);
        Assert.Equal(order.SubTotal, result.TotalAmount);
        Assert.Equal(PaymentStatus.Pending, order.Payment!.Status);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Equal(3, order.Items.Count);
        Assert.Empty(await f.Db.CartItems.ToListAsync());
    }

    [Fact]
    public async Task Checkout_rejects_a_missing_product_instead_of_silently_dropping_its_line()
    {
        using var f = await Fixture.CreateAsync();
        f.Cart.Items.Add(new CartItem { ProductId = 98765, Quantity = 1 });
        await f.Db.SaveChangesAsync();
        f.Db.ChangeTracker.Clear();
        await f.AssertRejectedAsync(() => f.Orders.CreateOrderAsync(f.Checkout(), Fixture.UserId));
    }

    [Fact]
    public async Task Checkout_rejects_aggregate_quantity_overflow_in_stored_cart()
    {
        using var f = await Fixture.CreateAsync();
        f.Product.TrackInventory = false;
        var line = f.Cart.Items.Single();
        line.ProductVariant = null;
        line.ProductVariantId = null;
        line.Quantity = int.MaxValue;
        f.Cart.Items.Add(new CartItem { Product = f.Product, Quantity = 1 });
        await f.Db.SaveChangesAsync();
        await f.AssertRejectedAsync(() => f.Orders.CreateOrderAsync(f.Checkout(), Fixture.UserId));
    }

    [Theory]
    [InlineData("product")]
    [InlineData("variant")]
    [InlineData("stock")]
    [InlineData("price")]
    public async Task Rejected_add_does_not_create_an_empty_cart(string invalidity)
    {
        using var f = await Fixture.CreateAsync();
        if (invalidity == "product") f.Product.IsActive = false;
        if (invalidity == "variant") f.Variant.IsActive = false;
        if (invalidity == "stock") f.Product.StockQuantity = 0;
        if (invalidity == "price") f.Variant.PriceAdjustment = -10m;
        await f.Db.SaveChangesAsync();
        await f.AssertRejectedAsync(() => f.Carts.AddToCartAsync("new-customer", new AddToCartDto
        {
            ProductId = f.Product.Id, ProductVariantId = f.Variant.Id, Quantity = 1
        }));
        Assert.False(await f.Db.Carts.AnyAsync(c => c.UserId == "new-customer"));
    }

    [Fact]
    public async Task Zero_update_removes_even_an_unavailable_line_without_touching_inventory()
    {
        using var f = await Fixture.CreateAsync();
        f.Product.IsActive = false;
        f.Variant.IsActive = false;
        f.Variant.PriceAdjustment = -10m;
        await f.Db.SaveChangesAsync();
        var result = await f.Carts.UpdateCartItemAsync(Fixture.UserId, f.Cart.Items.Single().Id,
            new UpdateCartItemDto { Quantity = 0 });
        Assert.Empty(result.Items);
        Assert.Equal(0, result.ItemCount);
        f.Db.ChangeTracker.Clear();
        Assert.Empty(await f.Db.CartItems.ToListAsync());
        Assert.Equal(10, (await f.Db.Products.SingleAsync()).StockQuantity);
        Assert.Equal(10, (await f.Db.ProductVariants.SingleAsync()).StockQuantity);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Cart_accepts_positive_effective_prices_with_negative_adjustments_and_untracked_product_stock(bool update)
    {
        using var f = await Fixture.CreateAsync();
        f.Product.TrackInventory = false;
        f.Product.StockQuantity = 0;
        f.Variant.PriceAdjustment = -2m;
        await f.Db.SaveChangesAsync();
        var result = update
            ? await f.Carts.UpdateCartItemAsync(Fixture.UserId, f.Cart.Items.Single().Id, new UpdateCartItemDto { Quantity = 3 })
            : await f.Carts.AddToCartAsync(Fixture.UserId, new AddToCartDto
            {
                ProductId = f.Product.Id, ProductVariantId = f.Variant.Id, Quantity = 1
            });
        Assert.Equal(3, Assert.Single(result.Items).Quantity);
        Assert.Equal((10m - 2m) * 3, result.SubTotal);
        f.Db.ChangeTracker.Clear();
        Assert.Equal(3, (await f.Db.CartItems.SingleAsync()).Quantity);
        Assert.Equal(0, (await f.Db.Products.SingleAsync()).StockQuantity);
        Assert.Equal(10, (await f.Db.ProductVariants.SingleAsync()).StockQuantity);
    }

    [Fact]
    public async Task Successful_add_creates_and_persists_a_new_cart()
    {
        using var f = await Fixture.CreateAsync();
        var result = await f.Carts.AddToCartAsync("new-customer", new AddToCartDto
        {
            ProductId = f.Product.Id, ProductVariantId = f.Variant.Id, Quantity = 1
        });
        Assert.Equal(1, Assert.Single(result.Items).Quantity);
        f.Db.ChangeTracker.Clear();
        var cart = await f.Db.Carts.Include(c => c.Items).SingleAsync(c => c.UserId == "new-customer");
        Assert.Equal(1, Assert.Single(cart.Items).Quantity);
    }

    [Theory]
    [InlineData(DiscountType.Percentage, 100)]
    [InlineData(DiscountType.FixedAmount, 100)]
    [InlineData(DiscountType.FreeShipping, 100)]
    [InlineData(DiscountType.Percentage, 20)]
    public async Task Checkout_preserves_tax_shipping_coupon_and_payment_totals(DiscountType type, int threshold)
    {
        using var f = await Fixture.CreateAsync();
        var coupon = new Coupon
        {
            Code = "SAVE", DiscountType = type, DiscountValue = 10m,
            StartDate = DateTime.UtcNow.AddDays(-1), EndDate = DateTime.UtcNow.AddDays(1)
        };
        f.Db.Coupons.Add(coupon);
        f.Db.SiteSettings.AddRange(new SiteSetting { Key = "TaxRate", Value = "10" },
            new SiteSetting { Key = "DefaultShippingCost", Value = "5" },
            new SiteSetting { Key = "FreeShippingThreshold", Value = threshold.ToString() });
        await f.Db.SaveChangesAsync();
        f.Db.ChangeTracker.Clear();
        var request = f.Checkout();
        request.CouponCode = coupon.Code;
        var result = await f.Orders.CreateOrderAsync(request, Fixture.UserId);
        Assert.Equal(0, f.Boundary.OutsideCalls);
        f.Db.ChangeTracker.Clear();
        var order = await f.Db.Orders.Include(o => o.Payment).SingleAsync();
        var subtotal = (10m + 2m) * 2;
        var tax = subtotal * (10m / 100m);
        var shipping = subtotal >= threshold || type == DiscountType.FreeShipping ? 0m : 5m;
        var discount = type == DiscountType.Percentage ? subtotal * (10m / 100m)
            : type == DiscountType.FixedAmount ? 10m : 0m;
        Assert.Equal(subtotal, order.SubTotal);
        Assert.Equal(tax, order.TaxAmount);
        Assert.Equal(shipping, order.ShippingCost);
        Assert.Equal(discount, order.DiscountAmount);
        Assert.Equal(subtotal + tax + shipping - discount, order.TotalAmount);
        Assert.Equal(order.TotalAmount, result.TotalAmount);
        Assert.Equal(order.TotalAmount, order.Payment!.Amount);
        Assert.Equal(PaymentMethod.CashOnDelivery, order.Payment.Method);
        Assert.Equal(1, (await f.Db.Coupons.SingleAsync()).TimesUsed);
    }

    [Fact]
    public async Task Zero_update_can_remove_a_stored_line_whose_product_no_longer_exists()
    {
        using var f = await Fixture.CreateAsync();
        var orphan = new CartItem { ProductId = 98765, Quantity = 1 };
        f.Cart.Items.Add(orphan);
        await f.Db.SaveChangesAsync();
        f.Db.ChangeTracker.Clear();
        var result = await f.Carts.UpdateCartItemAsync(Fixture.UserId, orphan.Id,
            new UpdateCartItemDto { Quantity = 0 });
        Assert.Equal(2, Assert.Single(result.Items).Quantity);
        f.Db.ChangeTracker.Clear();
        Assert.False(await f.Db.CartItems.AnyAsync(i => i.Id == orphan.Id));
        Assert.Equal(10, (await f.Db.Products.SingleAsync()).StockQuantity);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Cart_rejects_an_orphaned_sibling_before_mutating_a_valid_line(bool update)
    {
        using var f = await Fixture.CreateAsync();
        var lineId = f.Cart.Items.Single().Id;
        f.Cart.Items.Add(new CartItem { ProductId = 98765, Quantity = 1 });
        await f.Db.SaveChangesAsync();
        f.Db.ChangeTracker.Clear();
        await f.AssertRejectedAsync(() => update
            ? f.Carts.UpdateCartItemAsync(Fixture.UserId, lineId, new UpdateCartItemDto { Quantity = 3 })
            : f.Carts.AddToCartAsync(Fixture.UserId, new AddToCartDto
            {
                ProductId = f.Product.Id, ProductVariantId = f.Variant.Id, Quantity = 1
            }));
    }

    [Fact]
    public async Task Reading_an_orphaned_cart_reports_an_unavailable_product_instead_of_crashing()
    {
        using var f = await Fixture.CreateAsync();
        f.Cart.Items.Add(new CartItem { ProductId = 98765, Quantity = 1 });
        await f.Db.SaveChangesAsync();
        f.Db.ChangeTracker.Clear();
        await f.AssertRejectedAsync(() => f.Carts.GetCartAsync(Fixture.UserId));
    }

    private sealed class SerializableBoundary(UnitOfWork inner) : IUnitOfWork
    {
        private bool _inside;
        public int Executions { get; private set; }
        public int OutsideCalls { get; private set; }
        public int InsideCalls { get; private set; }
        public IGenericRepository<T> Repository<T>() where T : BaseEntity
        {
            if (_inside) InsideCalls++; else OutsideCalls++;
            return inner.Repository<T>();
        }
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            if (_inside) InsideCalls++; else OutsideCalls++;
            return inner.SaveChangesAsync(cancellationToken);
        }
        public Task<T> ExecuteSerializableAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken = default)
        {
            Executions++;
            return inner.ExecuteSerializableAsync(async () =>
            {
                _inside = true;
                try { return await work(); }
                finally { _inside = false; }
            }, cancellationToken);
        }
        public void Dispose() => inner.Dispose();
    }

    private sealed class Fixture : IDisposable
    {
        public const string UserId = "commerce-customer";
        public ApplicationDbContext Db { get; }
        public CartService Carts { get; }
        public OrderService Orders { get; }
        public SerializableBoundary Boundary { get; }
        public Product Product { get; private set; } = null!;
        public ProductVariant Variant { get; private set; } = null!;
        public Cart Cart { get; private set; } = null!;
        public Address OwnAddress { get; private set; } = null!;
        public Address ForeignAddress { get; private set; } = null!;

        private Fixture()
        {
            Db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase($"commerce-safety-{Guid.NewGuid()}").Options);
            var unit = Boundary = new SerializableBoundary(new UnitOfWork(Db));
            var mapper = new MapperConfiguration(c => c.AddProfile<MappingProfiles>()).CreateMapper();
            Carts = new CartService(unit);
            Orders = new OrderService(unit, mapper, new CouponService(unit, mapper));
        }

        public static async Task<Fixture> CreateAsync()
        {
            var f = new Fixture();
            f.Db.Users.AddRange(new ApplicationUser { Id = UserId }, new ApplicationUser { Id = "other-customer" });
            f.OwnAddress = new Address { UserId = UserId };
            f.ForeignAddress = new Address { UserId = "other-customer" };
            f.Product = new Product { Name = "Safe product", Slug = "safe-product", SKU = "SAFE", Price = 10m, StockQuantity = 10 };
            f.Variant = new ProductVariant { Name = "Blue", SKU = "SAFE-BLUE", Product = f.Product, StockQuantity = 10, PriceAdjustment = 2m };
            f.Cart = new Cart { UserId = UserId };
            f.Cart.Items.Add(new CartItem { Product = f.Product, ProductVariant = f.Variant, Quantity = 2 });
            f.Db.AddRange(f.OwnAddress, f.ForeignAddress, f.Product, f.Variant, f.Cart);
            await f.Db.SaveChangesAsync();
            return f;
        }

        public CreateOrderDto Checkout() => new()
        {
            ShippingAddressId = OwnAddress.Id,
            BillingAddressId = OwnAddress.Id,
            PaymentMethod = PaymentMethod.CashOnDelivery
        };

        public async Task AssertUnchangedAsync()
        {
            Assert.Equal(10, Product.StockQuantity);
            Assert.Equal(10, Variant.StockQuantity);
            Assert.Equal(2, Assert.Single(Cart.Items).Quantity);
            Assert.DoesNotContain(Db.ChangeTracker.Entries(), e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted);
            Db.ChangeTracker.Clear();
            Assert.Empty(await Db.Orders.ToListAsync());
            Assert.Empty(await Db.Payments.ToListAsync());
            Assert.Equal(2, (await Db.CartItems.SingleAsync()).Quantity);
            Assert.Equal(10, (await Db.Products.SingleAsync(p => p.Id == Product.Id)).StockQuantity);
        }

        public async Task AssertRejectedAsync(Func<Task> action)
        {
            var lines = await Db.CartItems.AsNoTracking().OrderBy(i => i.Id)
                .Select(i => new { i.Id, i.ProductId, i.ProductVariantId, i.Quantity }).ToArrayAsync();
            var products = await Db.Products.AsNoTracking().OrderBy(p => p.Id)
                .Select(p => new { p.Id, p.StockQuantity }).ToArrayAsync();
            var variants = await Db.ProductVariants.AsNoTracking().OrderBy(v => v.Id)
                .Select(v => new { v.Id, v.StockQuantity }).ToArrayAsync();
            await Assert.ThrowsAsync<BadRequestException>(action);
            Assert.DoesNotContain(Db.ChangeTracker.Entries(), e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted);
            Db.ChangeTracker.Clear();
            Assert.Equal(lines, await Db.CartItems.AsNoTracking().OrderBy(i => i.Id)
                .Select(i => new { i.Id, i.ProductId, i.ProductVariantId, i.Quantity }).ToArrayAsync());
            Assert.Equal(products, await Db.Products.AsNoTracking().OrderBy(p => p.Id)
                .Select(p => new { p.Id, p.StockQuantity }).ToArrayAsync());
            Assert.Equal(variants, await Db.ProductVariants.AsNoTracking().OrderBy(v => v.Id)
                .Select(v => new { v.Id, v.StockQuantity }).ToArrayAsync());
            Assert.Empty(await Db.Orders.ToListAsync());
            Assert.Empty(await Db.Payments.ToListAsync());
        }

        public void Dispose() => Db.Dispose();
    }
}
