using ECommerceBackend.Domain.Entities;
using ECommerceBackend.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;

namespace ECommerceBackend.Infrastructure.Data.Seeds;

public static class DataSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        var configuration = serviceProvider.GetRequiredService<IConfiguration>();
        var adminEmail = configuration["BootstrapAdmin:Email"];
        var adminPassword = configuration["BootstrapAdmin:Password"];
        if (string.IsNullOrWhiteSpace(adminEmail)
            || !System.Net.Mail.MailAddress.TryCreate(adminEmail, out var address)
            || !string.Equals(address.Address, adminEmail, StringComparison.Ordinal))
            throw new InvalidOperationException("BootstrapAdmin:Email must be configured explicitly as a valid email address before seeding.");
        if (string.IsNullOrWhiteSpace(adminPassword) || adminPassword.Length < 12)
            throw new InvalidOperationException("BootstrapAdmin:Password must be configured explicitly with at least 12 characters before seeding.");

        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        // Check the configured Identity password policy on an unsaved candidate, before database access.
        var candidate = new ApplicationUser { UserName = adminEmail, Email = adminEmail };
        foreach (var validator in userManager.PasswordValidators)
        {
            var result = await validator.ValidateAsync(userManager, candidate, adminPassword);
            if (!result.Succeeded)
                throw new InvalidOperationException("BootstrapAdmin:Password does not satisfy the configured Identity password policy.");
        }

        // Apply schema through an explicit maintenance command before calling the data seeder.
        // Identity's EF stores and catalog operations resolve this same scoped context.
        // InMemory fixtures cannot transact; production relational providers must transact.
        await using var transaction = context.Database.IsRelational()
            ? await context.Database.BeginTransactionAsync()
            : null;

        // Resolve collisions before writing roles or catalog data; never promote an existing account.
        var existingAdmin = await userManager.FindByEmailAsync(adminEmail);
        if (existingAdmin != null && !await userManager.IsInRoleAsync(existingAdmin, "Admin"))
            throw new InvalidOperationException("Bootstrap administrator conflicts with an existing non-administrator account.");

        await SeedRolesAsync(roleManager);
        if (existingAdmin == null)
            await SeedAdminUserAsync(userManager, adminEmail, adminPassword);
        await SeedSiteSettingsAsync(context);
        await SeedCategoriesAsync(context);
        await SeedProductsAsync(context);
        await SeedBannersAsync(context);
        await SeedCouponsAsync(context);
        if (transaction != null)
            await transaction.CommitAsync();
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        string[] roles = ["Admin", "Customer"];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(role));
                if (!result.Succeeded)
                    throw new InvalidOperationException("Bootstrap role creation failed.");
            }
        }
    }

    private static async Task SeedAdminUserAsync(UserManager<ApplicationUser> userManager, string email, string password)
    {
        var admin = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = "Admin",
            LastName = "User",
            EmailConfirmed = true,
            IsActive = true
        };

        var result = await userManager.CreateAsync(admin, password);
        if (!result.Succeeded)
            throw new InvalidOperationException("Bootstrap administrator creation failed.");
        var roleResult = await userManager.AddToRoleAsync(admin, "Admin");
        if (!roleResult.Succeeded)
            throw new InvalidOperationException("Bootstrap administrator role assignment failed.");
    }

    private static async Task SeedSiteSettingsAsync(ApplicationDbContext context)
    {
        var settings = new List<SiteSetting>
        {
            new() { Key = "StoreName", Value = "My E-Commerce Store", DisplayName = "Store Name", Group = "General", ValueType = "string", IsPublic = true },
            new() { Key = "StoreEmail", Value = "contact@store.com", DisplayName = "Store Email", Group = "General", ValueType = "string", IsPublic = true },
            new() { Key = "StorePhone", Value = "+1-555-0100", DisplayName = "Store Phone", Group = "General", ValueType = "string", IsPublic = true },
            new() { Key = "Currency", Value = "USD", DisplayName = "Currency", Group = "General", ValueType = "string", IsPublic = true },
            new() { Key = "LogoUrl", Value = "/images/logo.png", DisplayName = "Logo URL", Group = "Appearance", ValueType = "string", IsPublic = true },
            new() { Key = "PrimaryColor", Value = "#1976D2", DisplayName = "Primary Color", Group = "Appearance", ValueType = "color", IsPublic = true },
            new() { Key = "SecondaryColor", Value = "#424242", DisplayName = "Secondary Color", Group = "Appearance", ValueType = "color", IsPublic = true },
            new() { Key = "TaxRate", Value = "8.5", DisplayName = "Tax Rate (%)", Group = "Tax", ValueType = "decimal", IsPublic = false },
            new() { Key = "TaxIncluded", Value = "false", DisplayName = "Tax Included in Price", Group = "Tax", ValueType = "bool", IsPublic = false },
            new() { Key = "FreeShippingThreshold", Value = "50", DisplayName = "Free Shipping Threshold ($)", Group = "Shipping", ValueType = "decimal", IsPublic = true },
            new() { Key = "DefaultShippingCost", Value = "5.99", DisplayName = "Default Shipping Cost ($)", Group = "Shipping", ValueType = "decimal", IsPublic = true },
            new() { Key = "StoreDescription", Value = "Your one-stop shop for everything you need.", DisplayName = "Store Description", Group = "General", ValueType = "string", IsPublic = true },
        };

        var existingKeys = (await context.SiteSettings.Select(s => s.Key).ToListAsync()).ToHashSet(StringComparer.Ordinal);
        context.SiteSettings.AddRange(settings.Where(s => !existingKeys.Contains(s.Key)));
        await context.SaveChangesAsync();
    }

    private static async Task SeedCategoriesAsync(ApplicationDbContext context)
    {
        var categories = new List<Category>
        {
            new() { Name = "Electronics", Slug = "electronics", Description = "Electronic devices and gadgets", DisplayOrder = 1, IsActive = true },
            new() { Name = "Clothing", Slug = "clothing", Description = "Apparel and fashion", DisplayOrder = 2, IsActive = true },
            new() { Name = "Home & Garden", Slug = "home-garden", Description = "Home decor and garden supplies", DisplayOrder = 3, IsActive = true },
            new() { Name = "Books", Slug = "books", Description = "Books and publications", DisplayOrder = 4, IsActive = true },
            new() { Name = "Sports", Slug = "sports", Description = "Sports equipment and accessories", DisplayOrder = 5, IsActive = true },
            new() { Name = "Beauty", Slug = "beauty", Description = "Beauty and personal care products", DisplayOrder = 6, IsActive = true },
        };

        var existingSlugs = (await context.Categories.Select(c => c.Slug).ToListAsync()).ToHashSet(StringComparer.Ordinal);
        context.Categories.AddRange(categories.Where(c => !existingSlugs.Contains(c.Slug)));
        await context.SaveChangesAsync();

        // Add subcategories
        var electronics = await context.Categories.FirstAsync(c => c.Slug == "electronics");
        var clothing = await context.Categories.FirstAsync(c => c.Slug == "clothing");

        var subCategories = new List<Category>
        {
            new() { Name = "Smartphones", Slug = "smartphones", ParentCategoryId = electronics.Id, DisplayOrder = 1, IsActive = true },
            new() { Name = "Laptops", Slug = "laptops", ParentCategoryId = electronics.Id, DisplayOrder = 2, IsActive = true },
            new() { Name = "Audio", Slug = "audio", ParentCategoryId = electronics.Id, DisplayOrder = 3, IsActive = true },
            new() { Name = "Men's Clothing", Slug = "mens-clothing", ParentCategoryId = clothing.Id, DisplayOrder = 1, IsActive = true },
            new() { Name = "Women's Clothing", Slug = "womens-clothing", ParentCategoryId = clothing.Id, DisplayOrder = 2, IsActive = true },
        };

        context.Categories.AddRange(subCategories.Where(c => !existingSlugs.Contains(c.Slug)));
        await context.SaveChangesAsync();
    }

    private static async Task SeedProductsAsync(ApplicationDbContext context)
    {
        var smartphones = await context.Categories.FirstAsync(c => c.Slug == "smartphones");
        var laptops = await context.Categories.FirstAsync(c => c.Slug == "laptops");
        var audio = await context.Categories.FirstAsync(c => c.Slug == "audio");
        var mens = await context.Categories.FirstAsync(c => c.Slug == "mens-clothing");
        var womens = await context.Categories.FirstAsync(c => c.Slug == "womens-clothing");
        var home = await context.Categories.FirstAsync(c => c.Slug == "home-garden");
        var books = await context.Categories.FirstAsync(c => c.Slug == "books");
        var sports = await context.Categories.FirstAsync(c => c.Slug == "sports");
        var beauty = await context.Categories.FirstAsync(c => c.Slug == "beauty");

        var products = new List<Product>
        {
            new() { Name = "Premium Smartphone X1", Slug = "premium-smartphone-x1", SKU = "PHONE-001", Price = 999.99m, CompareAtPrice = 1199.99m, StockQuantity = 50, CategoryId = smartphones.Id, ShortDescription = "Latest flagship smartphone", Description = "Experience cutting-edge technology with our Premium Smartphone X1.", IsFeatured = true, Weight = 0.2m },
            new() { Name = "Budget Phone Lite", Slug = "budget-phone-lite", SKU = "PHONE-002", Price = 299.99m, StockQuantity = 100, CategoryId = smartphones.Id, ShortDescription = "Affordable smart phone", Weight = 0.18m },
            new() { Name = "Pro Laptop 15", Slug = "pro-laptop-15", SKU = "LAPTOP-001", Price = 1499.99m, CompareAtPrice = 1799.99m, StockQuantity = 30, CategoryId = laptops.Id, ShortDescription = "Powerful laptop for professionals", IsFeatured = true, Weight = 2.1m },
            new() { Name = "Student Laptop 14", Slug = "student-laptop-14", SKU = "LAPTOP-002", Price = 699.99m, StockQuantity = 45, CategoryId = laptops.Id, ShortDescription = "Perfect for students", Weight = 1.8m },
            new() { Name = "Wireless Headphones Pro", Slug = "wireless-headphones-pro", SKU = "AUDIO-001", Price = 249.99m, StockQuantity = 80, CategoryId = audio.Id, ShortDescription = "Premium noise-cancelling headphones", IsFeatured = true, Weight = 0.3m },
            new() { Name = "Bluetooth Speaker Mini", Slug = "bluetooth-speaker-mini", SKU = "AUDIO-002", Price = 49.99m, StockQuantity = 150, CategoryId = audio.Id, ShortDescription = "Portable Bluetooth speaker", Weight = 0.5m },
            new() { Name = "Classic Cotton T-Shirt", Slug = "classic-cotton-tshirt", SKU = "CLOTH-001", Price = 29.99m, StockQuantity = 200, CategoryId = mens.Id, ShortDescription = "Comfortable cotton t-shirt", Weight = 0.2m },
            new() { Name = "Slim Fit Jeans", Slug = "slim-fit-jeans", SKU = "CLOTH-002", Price = 59.99m, StockQuantity = 120, CategoryId = mens.Id, ShortDescription = "Modern slim fit jeans", Weight = 0.5m },
            new() { Name = "Summer Floral Dress", Slug = "summer-floral-dress", SKU = "CLOTH-003", Price = 79.99m, StockQuantity = 80, CategoryId = womens.Id, ShortDescription = "Beautiful summer dress", IsFeatured = true, Weight = 0.3m },
            new() { Name = "Cozy Knit Sweater", Slug = "cozy-knit-sweater", SKU = "CLOTH-004", Price = 69.99m, StockQuantity = 60, CategoryId = womens.Id, ShortDescription = "Warm and cozy knit sweater", Weight = 0.4m },
            new() { Name = "Modern Table Lamp", Slug = "modern-table-lamp", SKU = "HOME-001", Price = 89.99m, StockQuantity = 40, CategoryId = home.Id, ShortDescription = "Stylish modern table lamp", Weight = 1.5m },
            new() { Name = "Indoor Plant Pot Set", Slug = "indoor-plant-pot-set", SKU = "HOME-002", Price = 34.99m, StockQuantity = 90, CategoryId = home.Id, ShortDescription = "Set of 3 ceramic plant pots", Weight = 2.0m },
            new() { Name = "Bestseller Novel Collection", Slug = "bestseller-novel-collection", SKU = "BOOK-001", Price = 45.99m, StockQuantity = 70, CategoryId = books.Id, ShortDescription = "Collection of 5 bestselling novels", Weight = 1.5m },
            new() { Name = "Programming Guide 2026", Slug = "programming-guide-2026", SKU = "BOOK-002", Price = 39.99m, StockQuantity = 55, CategoryId = books.Id, ShortDescription = "Complete programming guide", IsFeatured = true, Weight = 1.0m },
            new() { Name = "Yoga Mat Premium", Slug = "yoga-mat-premium", SKU = "SPORT-001", Price = 44.99m, StockQuantity = 100, CategoryId = sports.Id, ShortDescription = "Non-slip premium yoga mat", Weight = 1.2m },
            new() { Name = "Dumbbell Set 20kg", Slug = "dumbbell-set-20kg", SKU = "SPORT-002", Price = 79.99m, StockQuantity = 35, CategoryId = sports.Id, ShortDescription = "Adjustable dumbbell set", Weight = 20.0m },
            new() { Name = "Organic Face Cream", Slug = "organic-face-cream", SKU = "BEAUTY-001", Price = 34.99m, StockQuantity = 120, CategoryId = beauty.Id, ShortDescription = "Natural organic face cream", IsFeatured = true, Weight = 0.1m },
            new() { Name = "Hair Care Bundle", Slug = "hair-care-bundle", SKU = "BEAUTY-002", Price = 54.99m, StockQuantity = 65, CategoryId = beauty.Id, ShortDescription = "Complete hair care set", Weight = 0.8m },
            new() { Name = "Gaming Keyboard RGB", Slug = "gaming-keyboard-rgb", SKU = "ELEC-001", Price = 129.99m, StockQuantity = 70, CategoryId = laptops.Id, ShortDescription = "Mechanical gaming keyboard with RGB", Weight = 1.0m },
            new() { Name = "Wireless Mouse Ergonomic", Slug = "wireless-mouse-ergonomic", SKU = "ELEC-002", Price = 59.99m, StockQuantity = 95, CategoryId = laptops.Id, ShortDescription = "Ergonomic wireless mouse", Weight = 0.15m },
        };

        var existingSkus = (await context.Products.Select(p => p.SKU).ToListAsync()).ToHashSet(StringComparer.Ordinal);
        context.Products.AddRange(products.Where(p => !existingSkus.Contains(p.SKU)));
        await context.SaveChangesAsync();

        // Add variants to some products
        var tshirt = await context.Products.SingleAsync(p => p.SKU == "CLOTH-001");
        var jeans = await context.Products.SingleAsync(p => p.SKU == "CLOTH-002");

        var variants = new List<ProductVariant>
        {
            new() { Name = "Small / White", SKU = "CLOTH-001-SW", ProductId = tshirt.Id, Size = "S", Color = "White", StockQuantity = 50 },
            new() { Name = "Medium / White", SKU = "CLOTH-001-MW", ProductId = tshirt.Id, Size = "M", Color = "White", StockQuantity = 60 },
            new() { Name = "Large / White", SKU = "CLOTH-001-LW", ProductId = tshirt.Id, Size = "L", Color = "White", StockQuantity = 40 },
            new() { Name = "Small / Black", SKU = "CLOTH-001-SB", ProductId = tshirt.Id, Size = "S", Color = "Black", StockQuantity = 50 },
            new() { Name = "Medium / Black", SKU = "CLOTH-001-MB", ProductId = tshirt.Id, Size = "M", Color = "Black", StockQuantity = 60 },
            new() { Name = "30 / Blue", SKU = "CLOTH-002-30B", ProductId = jeans.Id, Size = "30", Color = "Blue", StockQuantity = 30 },
            new() { Name = "32 / Blue", SKU = "CLOTH-002-32B", ProductId = jeans.Id, Size = "32", Color = "Blue", StockQuantity = 40 },
            new() { Name = "34 / Blue", SKU = "CLOTH-002-34B", ProductId = jeans.Id, Size = "34", Color = "Blue", StockQuantity = 30 },
            new() { Name = "32 / Black", SKU = "CLOTH-002-32BK", ProductId = jeans.Id, Size = "32", Color = "Black", PriceAdjustment = 10, StockQuantity = 20 },
        };

        var existingVariantSkus = (await context.ProductVariants.Select(v => v.SKU).ToListAsync()).ToHashSet(StringComparer.Ordinal);
        context.ProductVariants.AddRange(variants.Where(v => !existingVariantSkus.Contains(v.SKU)));

        // Add images
        var phone = await context.Products.SingleAsync(p => p.SKU == "PHONE-001");
        var laptop = await context.Products.SingleAsync(p => p.SKU == "LAPTOP-001");

        var images = new List<ProductImage>
        {
            new() { Url = "https://placehold.co/600x400?text=Smartphone+X1", AltText = "Premium Smartphone X1", ProductId = phone.Id, IsPrimary = true, DisplayOrder = 1 },
            new() { Url = "https://placehold.co/600x400?text=Smartphone+X1+Back", AltText = "Premium Smartphone X1 Back", ProductId = phone.Id, DisplayOrder = 2 },
            new() { Url = "https://placehold.co/600x400?text=Pro+Laptop+15", AltText = "Pro Laptop 15", ProductId = laptop.Id, IsPrimary = true, DisplayOrder = 1 },
        };

        // Image slots identify defaults without replacing an operator's URL or alt text.
        var existingImageSlots = (await context.ProductImages.Select(i => new { i.ProductId, i.DisplayOrder }).ToListAsync())
            .Select(i => (i.ProductId, i.DisplayOrder)).ToHashSet();
        context.ProductImages.AddRange(images.Where(i => !existingImageSlots.Contains((i.ProductId, i.DisplayOrder))));
        await context.SaveChangesAsync();
    }

    private static async Task SeedBannersAsync(ApplicationDbContext context)
    {
        var banners = new List<Banner>
        {
            new() { Title = "Summer Sale", Subtitle = "Up to 50% off on selected items", ImageUrl = "https://placehold.co/1200x400?text=Summer+Sale", LinkUrl = "/products?sale=true", DisplayOrder = 1, Position = "hero", IsActive = true },
            new() { Title = "New Arrivals", Subtitle = "Check out the latest products", ImageUrl = "https://placehold.co/1200x400?text=New+Arrivals", LinkUrl = "/products?sort=newest", DisplayOrder = 2, Position = "hero", IsActive = true },
            new() { Title = "Free Shipping", Subtitle = "On orders over $50", ImageUrl = "https://placehold.co/1200x400?text=Free+Shipping", LinkUrl = "/products", DisplayOrder = 3, Position = "hero", IsActive = true },
        };

        var existingSlots = (await context.Banners.Select(b => new { b.Position, b.DisplayOrder }).ToListAsync())
            .Select(b => (b.Position, b.DisplayOrder)).ToHashSet();
        context.Banners.AddRange(banners.Where(b => !existingSlots.Contains((b.Position, b.DisplayOrder))));
        await context.SaveChangesAsync();
    }

    private static async Task SeedCouponsAsync(ApplicationDbContext context)
    {
        var coupons = new List<Coupon>
        {
            new() { Code = "WELCOME10", Description = "10% off for new customers", DiscountType = DiscountType.Percentage, DiscountValue = 10, MinimumOrderAmount = 20, StartDate = DateTime.UtcNow, EndDate = DateTime.UtcNow.AddMonths(6), UsageLimit = 1000, IsActive = true },
            new() { Code = "SUMMER20", Description = "$20 off summer special", DiscountType = DiscountType.FixedAmount, DiscountValue = 20, MinimumOrderAmount = 50, StartDate = DateTime.UtcNow, EndDate = DateTime.UtcNow.AddMonths(3), UsageLimit = 500, IsActive = true },
            new() { Code = "FREESHIP", Description = "Free shipping on any order", DiscountType = DiscountType.FreeShipping, DiscountValue = 0, StartDate = DateTime.UtcNow, EndDate = DateTime.UtcNow.AddMonths(1), UsageLimit = 200, IsActive = true },
        };

        var existingCodes = (await context.Coupons.Select(c => c.Code).ToListAsync()).ToHashSet(StringComparer.Ordinal);
        context.Coupons.AddRange(coupons.Where(c => !existingCodes.Contains(c.Code)));
        await context.SaveChangesAsync();
    }
}
