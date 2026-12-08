using AutoMapper;
using ECommerceBackend.Application.DTOs.Banners;
using ECommerceBackend.Application.DTOs.Categories;
using ECommerceBackend.Application.DTOs.Coupons;
using ECommerceBackend.Application.DTOs.Orders;
using ECommerceBackend.Application.DTOs.Products;
using ECommerceBackend.Application.DTOs.Reviews;
using ECommerceBackend.Application.DTOs.Settings;
using ECommerceBackend.Domain.Entities;

namespace ECommerceBackend.Application.Mappings;

public class MappingProfiles : Profile
{
    public MappingProfiles()
    {
        // Products
        CreateMap<Product, ProductDto>()
            .ForMember(d => d.CategoryName, o => o.MapFrom(s => s.Category.Name))
            .ForMember(d => d.PrimaryImageUrl, o => o.MapFrom(s =>
                s.Images.FirstOrDefault(i => i.IsPrimary) != null
                    ? s.Images.First(i => i.IsPrimary).Url
                    : s.Images.FirstOrDefault() != null ? s.Images.First().Url : null))
            .ForMember(d => d.AverageRating, o => o.MapFrom(s =>
                s.Reviews.Where(r => r.IsApproved).Select(r => (double?)r.Rating).Average() ?? 0))
            .ForMember(d => d.ReviewCount, o => o.MapFrom(s =>
                s.Reviews.Count(r => r.IsApproved)));

        CreateMap<Product, ProductDetailDto>()
            .ForMember(d => d.CategoryName, o => o.MapFrom(s => s.Category.Name))
            .ForMember(d => d.PrimaryImageUrl, o => o.MapFrom(s =>
                s.Images.FirstOrDefault(i => i.IsPrimary) != null
                    ? s.Images.First(i => i.IsPrimary).Url
                    : s.Images.FirstOrDefault() != null ? s.Images.First().Url : null))
            .ForMember(d => d.AverageRating, o => o.MapFrom(s =>
                s.Reviews.Where(r => r.IsApproved).Select(r => (double?)r.Rating).Average() ?? 0))
            .ForMember(d => d.ReviewCount, o => o.MapFrom(s =>
                s.Reviews.Count(r => r.IsApproved)));

        CreateMap<CreateProductDto, Product>();
        CreateMap<ProductImage, ProductImageDto>();
        CreateMap<CreateProductImageDto, ProductImage>();
        CreateMap<ProductVariant, ProductVariantDto>();
        CreateMap<CreateProductVariantDto, ProductVariant>();

        // Categories
        CreateMap<Category, CategoryDto>()
            .ForMember(d => d.ParentCategoryName, o => o.MapFrom(s =>
                s.ParentCategory != null ? s.ParentCategory.Name : null))
            .ForMember(d => d.ProductCount, o => o.MapFrom(s => s.Products.Count));

        CreateMap<Category, CategoryTreeDto>()
            .MaxDepth(16)
            .ForMember(d => d.ParentCategoryName, o => o.MapFrom(s =>
                s.ParentCategory != null ? s.ParentCategory.Name : null))
            .ForMember(d => d.ProductCount, o => o.MapFrom(s => s.Products.Count));

        CreateMap<CreateCategoryDto, Category>();

        // Orders
        CreateMap<Order, OrderDto>()
            .ForMember(d => d.ItemCount, o => o.MapFrom(s => s.Items.Count))
            .ForMember(d => d.CustomerName, o => o.MapFrom(s =>
                $"{s.User.FirstName} {s.User.LastName}"));

        CreateMap<Order, OrderDetailDto>()
            .ForMember(d => d.ItemCount, o => o.MapFrom(s => s.Items.Count))
            .ForMember(d => d.CustomerName, o => o.MapFrom(s =>
                $"{s.User.FirstName} {s.User.LastName}"))
            .ForMember(d => d.CustomerEmail, o => o.MapFrom(s => s.User.Email))
            .ForMember(d => d.CouponCode, o => o.MapFrom(s =>
                s.Coupon != null ? s.Coupon.Code : null));

        CreateMap<OrderItem, OrderItemDto>();
        CreateMap<Address, AddressDto>();
        CreateMap<CreateAddressDto, Address>();
        CreateMap<Payment, PaymentDto>();

        // Reviews
        CreateMap<Review, ReviewDto>()
            .ForMember(d => d.UserName, o => o.MapFrom(s =>
                $"{s.User.FirstName} {s.User.LastName}"))
            .ForMember(d => d.ProductName, o => o.MapFrom(s => s.Product.Name));

        // Coupons
        CreateMap<Coupon, CouponDto>();
        CreateMap<CreateCouponDto, Coupon>();

        // Settings
        CreateMap<SiteSetting, SiteSettingDto>();

        // Banners
        CreateMap<Banner, BannerDto>();
        CreateMap<CreateBannerDto, Banner>();
    }
}
