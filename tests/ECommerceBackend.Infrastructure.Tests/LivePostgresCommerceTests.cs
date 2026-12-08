using AutoMapper;
using ECommerceBackend.Application.Common;
using ECommerceBackend.Application.DTOs.Cart;
using ECommerceBackend.Application.DTOs.Orders;
using ECommerceBackend.Application.Mappings;
using ECommerceBackend.Application.Services;
using ECommerceBackend.Domain.Common;
using ECommerceBackend.Domain.Entities;
using ECommerceBackend.Domain.Enums;
using ECommerceBackend.Domain.Interfaces;
using ECommerceBackend.Infrastructure.Data;
using ECommerceBackend.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;
using Xunit.Abstractions;

namespace ECommerceBackend.Infrastructure.Tests;

// No host startup, schema operations, seed commands, or dotenv loading. Supplying either
// gate opts into validation; both must be valid before any connection is opened.
public sealed class LiveCommerceFactAttribute : FactAttribute
{
    public LiveCommerceFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ECOMMERCE_TEST_PROJECT_ID"))
            && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ECOMMERCE_TEST_DATABASE_URL")))
            Skip = "Opt-in only: requires the reviewed ECommerce PostgreSQL project ID and database URI.";
    }
}

public sealed class LivePostgresCommerceTests(ITestOutputHelper output)
{
    [LiveCommerceFact]
    public async Task Checkout_failure_after_real_SaveChanges_rolls_back_order_payment_stock_coupon_and_cart()
    {
        await using var fixture = await LiveFixture.CreateAsync(output, stock: 5, customers: 1, quantity: 2);
        var observedSavedDatabaseRows = false;
        await using (var db = await fixture.OpenContextAsync())
        {
            using var unit = new ObservedUnitOfWork(db, fixture, afterSave: async () =>
            {
                Assert.NotNull(db.Database.CurrentTransaction);
                // These SQL queries execute AFTER the real SaveChanges, inside its uncommitted
                // transaction. They cannot be satisfied just by tracked objects in memory.
                Assert.Equal(1, await db.Orders.CountAsync(o => o.UserId == fixture.UserIds[0]));
                var paymentIds = fixture.Ids<Payment>();
                Assert.NotEmpty(paymentIds);
                Assert.Equal(1, await db.Payments.CountAsync(p => paymentIds.Contains(p.Id)));
                Assert.Equal(3, await db.Products.Where(p => p.Id == fixture.ProductId)
                    .Select(p => p.StockQuantity).SingleAsync());
                Assert.Equal(3, await db.ProductVariants.Where(v => v.Id == fixture.VariantId)
                    .Select(v => v.StockQuantity).SingleAsync());
                Assert.Equal(1, await db.Coupons.Where(c => c.Id == fixture.CouponId)
                    .Select(c => c.TimesUsed).SingleAsync());
                Assert.False(await db.CartItems.AnyAsync(i => i.CartId == fixture.CartIds[0]));
                observedSavedDatabaseRows = true;
                throw new InjectedCheckoutFailure();
            });
            await Assert.ThrowsAsync<InjectedCheckoutFailure>(() => Orders(unit)
                .CreateOrderAsync(fixture.Checkout(0, useCoupon: true), fixture.UserIds[0]));
            Assert.Equal(1, unit.SuccessfulSaves);
            Assert.Null(db.Database.CurrentTransaction);
        }

        Assert.True(observedSavedDatabaseRows);
        await using var fresh = await fixture.OpenContextAsync();
        Assert.False(await fresh.Orders.AnyAsync(o => fixture.UserIds.Contains(o.UserId)));
        var attemptedOrders = fixture.Ids<Order>();
        var attemptedPayments = fixture.Ids<Payment>();
        var attemptedItems = fixture.Ids<OrderItem>();
        Assert.NotEmpty(attemptedOrders);
        Assert.NotEmpty(attemptedItems);
        Assert.False(await fresh.Payments.AnyAsync(p => attemptedPayments.Contains(p.Id)
            || attemptedOrders.Contains(p.OrderId)));
        Assert.False(await fresh.OrderItems.AnyAsync(i => attemptedItems.Contains(i.Id)
            || i.ProductId == fixture.ProductId));
        Assert.Equal(5, await fresh.Products.Where(p => p.Id == fixture.ProductId)
            .Select(p => p.StockQuantity).SingleAsync());
        Assert.Equal(5, await fresh.ProductVariants.Where(v => v.Id == fixture.VariantId)
            .Select(v => v.StockQuantity).SingleAsync());
        Assert.Equal(0, await fresh.Coupons.Where(c => c.Id == fixture.CouponId)
            .Select(c => c.TimesUsed).SingleAsync());
        var line = await fresh.CartItems.AsNoTracking().SingleAsync(i => i.CartId == fixture.CartIds[0]);
        Assert.Equal(2, line.Quantity);
        Assert.Equal(fixture.ProductId, line.ProductId);
        Assert.Equal(fixture.VariantId, line.ProductVariantId);
    }

    [LiveCommerceFact]
    public async Task Concurrent_public_checkouts_for_final_stock_commit_exactly_one_complete_order()
    {
        await using var fixture = await LiveFixture.CreateAsync(output, stock: 1, customers: 2, quantity: 1);
        var barrier = new FirstSaveBarrier();
        (OrderDto? Order, Exception? Error)[] attempts;
        await using (var left = await fixture.OpenContextAsync())
        await using (var right = await fixture.OpenContextAsync())
        {
            Assert.NotSame(left, right);
            Assert.NotSame(left.Database.GetDbConnection(), right.Database.GetDbConnection());
            // Both services finish reading/validating the SAME last unit before either saves.
            // Only the first save waits; real UnitOfWork retries re-read DB state without
            // re-entering the barrier, sending messages, or doing other external work.
            using var leftUnit = new ObservedUnitOfWork(left, fixture, beforeFirstSave: barrier.ArriveAsync);
            using var rightUnit = new ObservedUnitOfWork(right, fixture, beforeFirstSave: barrier.ArriveAsync);
            attempts = await Task.WhenAll(
                AttemptAsync(Orders(leftUnit), fixture, 0),
                AttemptAsync(Orders(rightUnit), fixture, 1));
        }

        Assert.Equal(2, barrier.Arrivals);
        await using var fresh = await fixture.OpenContextAsync();
        var orders = await fresh.Orders.AsNoTracking().Include(o => o.Items).Include(o => o.Payment)
            .Where(o => fixture.UserIds.Contains(o.UserId)).ToListAsync();
        var order = Assert.Single(orders); // Also requires progress, not merely zero oversells.
        var attemptedOrderIds = fixture.Ids<Order>();
        var attemptedPaymentIds = fixture.Ids<Payment>();
        var attemptedItemIds = fixture.Ids<OrderItem>();
        var payments = await fresh.Payments.AsNoTracking().Where(p => attemptedPaymentIds.Contains(p.Id)
            || attemptedOrderIds.Contains(p.OrderId)).ToListAsync();
        var payment = Assert.Single(payments);
        Assert.Equal(order.Id, payment.OrderId);
        Assert.NotNull(order.Payment);
        Assert.Equal(payment.Id, order.Payment.Id);
        Assert.Equal(order.TotalAmount, payment.Amount);
        Assert.Equal(PaymentStatus.Pending, payment.Status);
        Assert.Equal(PaymentMethod.CashOnDelivery, payment.Method);
        Assert.Equal(OrderStatus.Pending, order.Status);
        var line = Assert.Single(await fresh.OrderItems.AsNoTracking().Where(i =>
            i.ProductId == fixture.ProductId || attemptedItemIds.Contains(i.Id)).ToListAsync());
        Assert.Equal(order.Id, line.OrderId);
        Assert.Equal(1, line.Quantity);
        Assert.Equal(fixture.VariantId, line.ProductVariantId);
        // Exact zero is stronger than just nonnegative, and checks both stock counters.
        Assert.Equal(0, await fresh.Products.Where(p => p.Id == fixture.ProductId)
            .Select(p => p.StockQuantity).SingleAsync());
        Assert.Equal(0, await fresh.ProductVariants.Where(v => v.Id == fixture.VariantId)
            .Select(v => v.StockQuantity).SingleAsync());
        Assert.Equal(0, await fresh.Coupons.Where(c => c.Id == fixture.CouponId)
            .Select(c => c.TimesUsed).SingleAsync());

        var winner = Array.FindIndex(attempts, a => a.Order != null);
        Assert.InRange(winner, 0, 1);
        Assert.Single(attempts, a => a.Order != null);
        Assert.Null(attempts[winner].Error);
        Assert.Equal(order.Id, attempts[winner].Order!.Id);
        Assert.Equal(fixture.UserIds[winner], order.UserId);
        var loser = 1 - winner;
        var rejection = Assert.IsType<BadRequestException>(attempts[loser].Error);
        Assert.Contains("Insufficient stock", rejection.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Null(attempts[loser].Order);
        Assert.False(await fresh.CartItems.AnyAsync(i => i.CartId == fixture.CartIds[winner]));
        var losingLine = await fresh.CartItems.AsNoTracking().SingleAsync(i => i.CartId == fixture.CartIds[loser]);
        Assert.Equal(1, losingLine.Quantity);
        Assert.Equal(fixture.ProductId, losingLine.ProductId);
        Assert.Equal(fixture.VariantId, losingLine.ProductVariantId);
    }

    [LiveCommerceFact]
    public async Task Checkout_state_is_durable_in_new_connection_and_services_after_writers_are_disposed()
    {
        await using var fixture = await LiveFixture.CreateAsync(output, stock: 5, customers: 1, quantity: 2);
        OrderDto result;
        await using (var writer = await fixture.OpenContextAsync())
        {
            using var unit = new ObservedUnitOfWork(writer, fixture);
            result = await Orders(unit).CreateOrderAsync(fixture.Checkout(0, useCoupon: true), fixture.UserIds[0]);
            Assert.Equal(1, unit.SuccessfulSaves);
        }

        // Setup and writer contexts are gone. Pooling is disabled, so this is also a fresh
        // physical PostgreSQL connection, not just ChangeTracker.Clear on the writer.
        // This proves durability across recreated scopes/connections within one process,
        // not across a process, OS, or database restart.
        await using var restarted = await fixture.OpenContextAsync();
        using var restartedUnit = new UnitOfWork(restarted);
        var detail = await Orders(restartedUnit).GetOrderByIdAsync(result.Id, fixture.UserIds[0]);
        Assert.NotNull(detail);
        Assert.Equal(result.OrderNumber, detail.OrderNumber);
        Assert.Equal(fixture.CouponCode, detail.CouponCode);
        var order = await restarted.Orders.AsNoTracking().Include(o => o.Items).Include(o => o.Payment)
            .SingleAsync(o => o.Id == result.Id && o.UserId == fixture.UserIds[0]);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Equal(fixture.AddressIds[0], order.ShippingAddressId);
        Assert.Equal(fixture.AddressIds[0], order.BillingAddressId);
        Assert.Equal(fixture.Marker, order.Notes);
        Assert.Equal(fixture.CouponId, order.CouponId);
        var item = Assert.Single(order.Items);
        Assert.Equal(fixture.ProductId, item.ProductId);
        Assert.Equal(fixture.VariantId, item.ProductVariantId);
        Assert.Equal(2, item.Quantity);
        Assert.Equal(12m, item.UnitPrice);
        Assert.Equal(24m, item.TotalPrice);
        Assert.Equal(24m, order.SubTotal);
        Assert.Equal(3m, order.DiscountAmount);
        // Respect existing read-only site settings; never overwrite global tax/shipping.
        Assert.Equal(Math.Max(0m, order.SubTotal + order.TaxAmount + order.ShippingCost - order.DiscountAmount),
            order.TotalAmount);
        Assert.Equal(result.TotalAmount, order.TotalAmount);
        Assert.Equal(detail.TotalAmount, order.TotalAmount);
        Assert.NotNull(order.Payment);
        Assert.Equal(order.Id, order.Payment.OrderId);
        Assert.Equal(order.TotalAmount, order.Payment.Amount);
        Assert.Equal(PaymentStatus.Pending, order.Payment.Status);
        Assert.Equal(PaymentMethod.CashOnDelivery, order.Payment.Method);
        var persistedPayment = await restarted.Payments.AsNoTracking().SingleAsync(p => p.OrderId == order.Id);
        Assert.Equal(order.Payment.Id, persistedPayment.Id);
        Assert.Equal(3, await restarted.Products.Where(p => p.Id == fixture.ProductId)
            .Select(p => p.StockQuantity).SingleAsync());
        Assert.Equal(3, await restarted.ProductVariants.Where(v => v.Id == fixture.VariantId)
            .Select(v => v.StockQuantity).SingleAsync());
        Assert.Equal(1, await restarted.Coupons.Where(c => c.Id == fixture.CouponId)
            .Select(c => c.TimesUsed).SingleAsync());
        Assert.False(await restarted.CartItems.AnyAsync(i => i.CartId == fixture.CartIds[0]));
        var cart = await new CartService(restartedUnit).GetCartAsync(fixture.UserIds[0]);
        Assert.Equal(fixture.CartIds[0], cart.Id);
        Assert.Empty(cart.Items);
        Assert.Equal(0, cart.ItemCount);
        Assert.Equal(0m, cart.SubTotal);
    }

    private static OrderService Orders(IUnitOfWork unit)
    {
        var mapper = new MapperConfiguration(c => c.AddProfile<MappingProfiles>()).CreateMapper();
        return new OrderService(unit, mapper, new CouponService(unit, mapper));
    }

    private static async Task<(OrderDto? Order, Exception? Error)> AttemptAsync(
        OrderService service, LiveFixture fixture, int customer)
    {
        // Await both attempts even if either fails, so finally cleanup never races a writer.
        try { return (await service.CreateOrderAsync(fixture.Checkout(customer, useCoupon: false), fixture.UserIds[customer]), null); }
        catch (Exception error) { return (null, error); }
    }

    private sealed class InjectedCheckoutFailure : Exception;

    private sealed class FirstSaveBarrier
    {
        private readonly TaskCompletionSource _bothReady = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _arrivals;
        public int Arrivals => Volatile.Read(ref _arrivals);
        public async Task ArriveAsync()
        {
            if (Interlocked.Increment(ref _arrivals) == 2) _bothReady.TrySetResult();
            await _bothReady.Task.WaitAsync(TimeSpan.FromSeconds(45));
        }
    }

    // Instrumentation only: repositories, SaveChanges, SERIALIZABLE begin/commit/rollback,
    // serialization retries, and tracker clearing all remain the REAL production UnitOfWork.
    private sealed class ObservedUnitOfWork(ApplicationDbContext db, LiveFixture fixture,
        Func<Task>? beforeFirstSave = null, Func<Task>? afterSave = null) : IUnitOfWork
    {
        private readonly UnitOfWork _inner = new(db);
        private bool _firstSave = true;
        public int SuccessfulSaves { get; private set; }
        public IGenericRepository<T> Repository<T>() where T : BaseEntity => _inner.Repository<T>();
        public Task<T> ExecuteSerializableAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken = default)
            => _inner.ExecuteSerializableAsync(work, cancellationToken);
        public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            fixture.RecordAdded(db); // Retain references even if retries clear the tracker.
            if (_firstSave)
            {
                _firstSave = false;
                if (beforeFirstSave != null) await beforeFirstSave();
            }
            var saved = await _inner.SaveChangesAsync(cancellationToken);
            Assert.True(saved > 0);
            SuccessfulSaves++;
            if (afterSave != null) await afterSave();
            return saved;
        }
        public void Dispose() => _inner.Dispose();
    }

    private sealed class LiveFixture : IAsyncDisposable
    {
        private readonly string _connectionString;
        private readonly ITestOutputHelper _output;
        private readonly object _trackingLock = new();
        private readonly HashSet<BaseEntity> _created = new(ReferenceEqualityComparer.Instance);
        public string Marker { get; } = $"qa_live_{Guid.NewGuid():N}";
        public string[] UserIds { get; private set; } = [];
        public int[] AddressIds { get; private set; } = [];
        public int[] CartIds { get; private set; } = [];
        public int ProductId { get; private set; }
        public int VariantId { get; private set; }
        public int CouponId { get; private set; }
        public string CouponCode => Marker;

        private LiveFixture(ITestOutputHelper output)
        {
            _output = output;
            Assert.Equal("autumn-dream-40460155", Environment.GetEnvironmentVariable("ECOMMERCE_TEST_PROJECT_ID"));
            var url = Environment.GetEnvironmentVariable("ECOMMERCE_TEST_DATABASE_URL");
            Assert.False(string.IsNullOrWhiteSpace(url), "ECOMMERCE_TEST_DATABASE_URL is mandatory for live verification.");
            var parsed = new NpgsqlConnectionStringBuilder(PostgresConnection.FromUri(url, "ECOMMERCE_TEST_DATABASE_URL"));
            if (!string.Equals(parsed.Host, "ep-young-wind-b95tnnk9.c-7.eu-central-1.aws.neon.tech",
                    StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Live verification requires the verified ECommerce endpoint.");
            Assert.Equal("ecommerce", parsed.Database);
            Assert.Equal("ecommerce_owner", parsed.Username);
            // A new physical connection for every scope is intentional durability evidence.
            parsed.Pooling = false;
            _connectionString = parsed.ConnectionString;
        }

        public async Task<ApplicationDbContext> OpenContextAsync()
        {
            var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseNpgsql(_connectionString).Options);
            try
            {
                await db.Database.OpenConnectionAsync();
                await using var command = db.Database.GetDbConnection().CreateCommand();
                command.CommandText = "SELECT current_database(), current_user";
                await using var reader = await command.ExecuteReaderAsync();
                Assert.True(await reader.ReadAsync());
                Assert.Equal("ecommerce", reader.GetString(0));
                Assert.Equal("ecommerce_owner", reader.GetString(1));
                return db;
            }
            catch { await db.DisposeAsync(); throw; }
        }

        public static async Task<LiveFixture> CreateAsync(ITestOutputHelper output, int stock, int customers, int quantity)
        {
            var fixture = new LiveFixture(output);
            fixture.UserIds = Enumerable.Range(0, customers).Select(i => $"{fixture.Marker}_{i}").ToArray();
            output.WriteLine($"Live fixture: {fixture.Marker}; users: {string.Join(",", fixture.UserIds)}");
            try
            {
                await using var db = await fixture.OpenContextAsync();
                var category = new Category { Name = fixture.Marker, Slug = $"{fixture.Marker}_category" };
                var product = new Product
                {
                    Name = fixture.Marker, Slug = $"{fixture.Marker}_product", SKU = $"{fixture.Marker}_p",
                    Category = category, Price = 10m, StockQuantity = stock, TrackInventory = true, IsActive = true
                };
                var variant = new ProductVariant
                {
                    Product = product, Name = $"{fixture.Marker}_variant", SKU = $"{fixture.Marker}_v",
                    PriceAdjustment = 2m, StockQuantity = stock, IsActive = true
                };
                var coupon = new Coupon
                {
                    Code = fixture.CouponCode, DiscountType = DiscountType.FixedAmount, DiscountValue = 3m,
                    StartDate = DateTime.UtcNow.AddDays(-1), EndDate = DateTime.UtcNow.AddDays(1),
                    IsActive = true, TimesUsed = 0, UsageLimit = 10
                };
                var addresses = fixture.UserIds.Select(id => new Address
                {
                    UserId = id, FullName = fixture.Marker, AddressLine1 = "QA fixture only",
                    City = "Test", State = "Test", Country = "US", PostalCode = "00000", Phone = "0000000000"
                }).ToArray();
                var carts = fixture.UserIds.Select(id => new Cart { UserId = id }).ToArray();
                // Non-login fixture identities: no passwords, roles, tokens, or admin seeding.
                db.Users.AddRange(fixture.UserIds.Select(id => new ApplicationUser { Id = id, UserName = id }));
                db.AddRange(category, product, variant, coupon);
                db.AddRange(addresses);
                db.AddRange(carts);
                fixture.RecordAdded(db);
                await db.SaveChangesAsync();
                fixture.ProductId = product.Id;
                fixture.VariantId = variant.Id;
                fixture.CouponId = coupon.Id;
                fixture.AddressIds = addresses.Select(a => a.Id).ToArray();
                fixture.CartIds = carts.Select(c => c.Id).ToArray();
                using var unit = new ObservedUnitOfWork(db, fixture);
                var service = new CartService(unit);
                foreach (var user in fixture.UserIds)
                {
                    var cart = await service.AddToCartAsync(user, new AddToCartDto
                    {
                        ProductId = product.Id, ProductVariantId = variant.Id, Quantity = quantity
                    });
                    Assert.Equal(quantity, Assert.Single(cart.Items).Quantity);
                }
                return fixture;
            }
            catch { await fixture.DisposeAsync(); throw; }
        }

        public CreateOrderDto Checkout(int customer, bool useCoupon) => new()
        {
            ShippingAddressId = AddressIds[customer], BillingAddressId = AddressIds[customer],
            PaymentMethod = PaymentMethod.CashOnDelivery, CouponCode = useCoupon ? CouponCode : null, Notes = Marker
        };

        public void RecordAdded(ApplicationDbContext db)
        {
            var added = db.ChangeTracker.Entries<BaseEntity>().Where(e => e.State == EntityState.Added)
                .Select(e => e.Entity).ToArray();
            lock (_trackingLock) foreach (var entity in added) _created.Add(entity);
        }

        public int[] Ids<T>() where T : BaseEntity
        {
            lock (_trackingLock) return _created.OfType<T>().Select(e => e.Id).Where(id => id > 0).Distinct().ToArray();
        }

        public async ValueTask DisposeAsync()
        {
            // await using guarantees this runs in finally, including failed assertions. Use
            // fresh contexts, never the failed transaction/tracker. No prefix/global deletes.
            // Abrupt process termination or DB unavailability can still prevent cleanup;
            // log exact fixture identities/IDs for narrowly targeted operator recovery.
            var orderIds = Ids<Order>();
            var cartIds = Ids<Cart>();
            await using (var cleanup = await OpenContextAsync())
            {
                // Recover exact owned orders even if a commit succeeded but its response was
                // lost. User IDs are full per-run GUID identities, never a starts-with match.
                var ownedOrders = await cleanup.Orders.Where(o => UserIds.Contains(o.UserId)).Select(o => o.Id).ToArrayAsync();
                orderIds = orderIds.Concat(ownedOrders).Distinct().ToArray();
                _output.WriteLine($"Cleanup {Marker}: orders=[{string.Join(",", orderIds)}], " +
                    $"payments=[{string.Join(",", Ids<Payment>())}], carts=[{string.Join(",", cartIds)}], " +
                    $"products=[{string.Join(",", Ids<Product>())}], variants=[{string.Join(",", Ids<ProductVariant>())}], " +
                    $"addresses=[{string.Join(",", Ids<Address>())}], coupons=[{string.Join(",", Ids<Coupon>())}], " +
                    $"categories=[{string.Join(",", Ids<Category>())}]");
                await using var transaction = await cleanup.Database.BeginTransactionAsync();
                // Dependent rows are bounded by captured parent IDs, including failed attempts.
                await cleanup.Payments.Where(p => orderIds.Contains(p.OrderId)).ExecuteDeleteAsync();
                await DeleteAsync<Payment>(cleanup);
                await cleanup.OrderItems.Where(i => orderIds.Contains(i.OrderId)).ExecuteDeleteAsync();
                await DeleteAsync<OrderItem>(cleanup);
                await cleanup.Orders.Where(o => orderIds.Contains(o.Id)).ExecuteDeleteAsync();
                await cleanup.CartItems.Where(i => cartIds.Contains(i.CartId)).ExecuteDeleteAsync();
                await DeleteAsync<CartItem>(cleanup);
                await DeleteAsync<Cart>(cleanup);
                await DeleteAsync<Address>(cleanup);
                await DeleteAsync<ProductVariant>(cleanup);
                await DeleteAsync<Product>(cleanup);
                await DeleteAsync<Coupon>(cleanup);
                await DeleteAsync<Category>(cleanup);
                await cleanup.Users.Where(u => UserIds.Contains(u.Id)).ExecuteDeleteAsync();
                await transaction.CommitAsync();
            }
            await using var verify = await OpenContextAsync();
            Assert.False(await verify.Users.AnyAsync(u => UserIds.Contains(u.Id)));
            Assert.False(await verify.Orders.AnyAsync(o => orderIds.Contains(o.Id) || UserIds.Contains(o.UserId)));
            Assert.False(await verify.Payments.AnyAsync(p => orderIds.Contains(p.OrderId)));
            Assert.False(await verify.OrderItems.AnyAsync(i => orderIds.Contains(i.OrderId)));
            Assert.False(await verify.CartItems.AnyAsync(i => cartIds.Contains(i.CartId)));
            await AssertRemovedAsync<Payment>(verify);
            await AssertRemovedAsync<OrderItem>(verify);
            await AssertRemovedAsync<CartItem>(verify);
            await AssertRemovedAsync<Cart>(verify);
            await AssertRemovedAsync<Address>(verify);
            await AssertRemovedAsync<ProductVariant>(verify);
            await AssertRemovedAsync<Product>(verify);
            await AssertRemovedAsync<Coupon>(verify);
            await AssertRemovedAsync<Category>(verify);
            _output.WriteLine($"Verified exact-fixture cleanup: {Marker}");
        }

        private Task<int> DeleteAsync<T>(ApplicationDbContext db) where T : BaseEntity
        {
            var ids = Ids<T>();
            return db.Set<T>().Where(e => ids.Contains(e.Id)).ExecuteDeleteAsync();
        }

        private async Task AssertRemovedAsync<T>(ApplicationDbContext db) where T : BaseEntity
        {
            var ids = Ids<T>();
            Assert.False(await db.Set<T>().AnyAsync(e => ids.Contains(e.Id)));
        }
    }
}
