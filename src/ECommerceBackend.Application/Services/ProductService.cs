using System.Text.RegularExpressions;
using AutoMapper;
using ECommerceBackend.Application.Common;
using ECommerceBackend.Application.DTOs.Products;
using ECommerceBackend.Application.Interfaces;
using ECommerceBackend.Domain.Entities;
using ECommerceBackend.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ECommerceBackend.Application.Services;

public class ProductService : IProductService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ICacheService _cache;

    public ProductService(IUnitOfWork unitOfWork, IMapper mapper, ICacheService cache)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _cache = cache;
    }

    public async Task<PagedResult<ProductDto>> GetProductsAsync(ProductQueryParameters parameters)
    {
        var query = _unitOfWork.Repository<Product>().Query()
            .Include(p => p.Category)
            .Include(p => p.Images)
            .Include(p => p.Reviews)
            .AsQueryable();

        // Filters
        if (parameters.CategoryId.HasValue)
            query = query.Where(p => p.CategoryId == parameters.CategoryId.Value);
        if (parameters.IsFeatured.HasValue)
            query = query.Where(p => p.IsFeatured == parameters.IsFeatured.Value);
        if (parameters.IsActive.HasValue)
            query = query.Where(p => p.IsActive == parameters.IsActive.Value);
        if (parameters.MinPrice.HasValue)
            query = query.Where(p => p.Price >= parameters.MinPrice.Value);
        if (parameters.MaxPrice.HasValue)
            query = query.Where(p => p.Price <= parameters.MaxPrice.Value);
        if (!string.IsNullOrWhiteSpace(parameters.Search))
            query = query.Where(p => p.Name.Contains(parameters.Search) || (p.ShortDescription != null && p.ShortDescription.Contains(parameters.Search)));

        // Sorting
        query = parameters.SortBy?.ToLower() switch
        {
            "price" => parameters.SortDescending ? query.OrderByDescending(p => p.Price) : query.OrderBy(p => p.Price),
            "name" => parameters.SortDescending ? query.OrderByDescending(p => p.Name) : query.OrderBy(p => p.Name),
            "created" => parameters.SortDescending ? query.OrderByDescending(p => p.CreatedAt) : query.OrderBy(p => p.CreatedAt),
            _ => query.OrderByDescending(p => p.CreatedAt)
        };

        var totalCount = await query.CountAsync();
        var items = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync();

        return new PagedResult<ProductDto>
        {
            Items = _mapper.Map<List<ProductDto>>(items),
            TotalCount = totalCount,
            Page = parameters.Page,
            PageSize = parameters.PageSize
        };
    }

    public async Task<ProductDetailDto?> GetProductByIdAsync(int id)
    {
        var product = await _unitOfWork.Repository<Product>().Query()
            .Include(p => p.Category)
            .Include(p => p.Images.OrderBy(i => i.DisplayOrder))
            .Include(p => p.Variants.Where(v => v.IsActive))
            .Include(p => p.Reviews.Where(r => r.IsApproved))
            .FirstOrDefaultAsync(p => p.Id == id);

        return product == null ? null : _mapper.Map<ProductDetailDto>(product);
    }

    public async Task<ProductDetailDto?> GetProductBySlugAsync(string slug)
    {
        var product = await _unitOfWork.Repository<Product>().Query()
            .Include(p => p.Category)
            .Include(p => p.Images.OrderBy(i => i.DisplayOrder))
            .Include(p => p.Variants.Where(v => v.IsActive))
            .Include(p => p.Reviews.Where(r => r.IsApproved))
            .FirstOrDefaultAsync(p => p.Slug == slug);

        return product == null ? null : _mapper.Map<ProductDetailDto>(product);
    }

    public async Task<ProductDto> CreateProductAsync(CreateProductDto dto)
    {
        var product = _mapper.Map<Product>(dto);
        product.Slug = GenerateSlug(dto.Name);

        // Ensure unique slug
        var existingSlug = await _unitOfWork.Repository<Product>().Query()
            .AnyAsync(p => p.Slug == product.Slug);
        if (existingSlug)
            product.Slug += $"-{DateTime.UtcNow.Ticks % 10000}";

        // Map images
        foreach (var imgDto in dto.Images)
        {
            product.Images.Add(_mapper.Map<ProductImage>(imgDto));
        }

        // Map variants
        foreach (var varDto in dto.Variants)
        {
            product.Variants.Add(_mapper.Map<ProductVariant>(varDto));
        }

        await _unitOfWork.Repository<Product>().AddAsync(product);
        await _unitOfWork.SaveChangesAsync();

        // Reload with category
        var created = await GetProductByIdAsync(product.Id);
        return _mapper.Map<ProductDto>(created);
    }

    public async Task<ProductDto> UpdateProductAsync(int id, UpdateProductDto dto)
    {
        var product = await _unitOfWork.Repository<Product>().Query()
            .Include(p => p.Images)
            .Include(p => p.Variants)
            .FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new NotFoundException(nameof(Product), id);

        product.Name = dto.Name;
        product.Slug = GenerateSlug(dto.Name);
        product.ShortDescription = dto.ShortDescription;
        product.Description = dto.Description;
        product.SKU = dto.SKU;
        product.Price = dto.Price;
        product.CompareAtPrice = dto.CompareAtPrice;
        product.CostPrice = dto.CostPrice;
        product.StockQuantity = dto.StockQuantity;
        product.LowStockThreshold = dto.LowStockThreshold;
        product.TrackInventory = dto.TrackInventory;
        product.IsActive = dto.IsActive;
        product.IsFeatured = dto.IsFeatured;
        product.Weight = dto.Weight;
        product.MetaTitle = dto.MetaTitle;
        product.MetaDescription = dto.MetaDescription;
        product.CategoryId = dto.CategoryId;

        // Replace images
        product.Images.Clear();
        foreach (var imgDto in dto.Images)
            product.Images.Add(_mapper.Map<ProductImage>(imgDto));

        // Replace variants
        product.Variants.Clear();
        foreach (var varDto in dto.Variants)
            product.Variants.Add(_mapper.Map<ProductVariant>(varDto));

        await _unitOfWork.Repository<Product>().UpdateAsync(product);
        await _unitOfWork.SaveChangesAsync();
        await _cache.RemoveAsync($"product:{id}");

        var updated = await GetProductByIdAsync(id);
        return _mapper.Map<ProductDto>(updated);
    }

    public async Task DeleteProductAsync(int id)
    {
        var product = await _unitOfWork.Repository<Product>().GetByIdAsync(id)
            ?? throw new NotFoundException(nameof(Product), id);

        await _unitOfWork.Repository<Product>().DeleteAsync(product);
        await _unitOfWork.SaveChangesAsync();
        await _cache.RemoveAsync($"product:{id}");
    }

    private static string GenerateSlug(string name)
    {
        var slug = name.ToLowerInvariant();
        slug = Regex.Replace(slug, @"[^a-z0-9\s-]", "");
        slug = Regex.Replace(slug, @"\s+", "-");
        slug = Regex.Replace(slug, @"-+", "-");
        return slug.Trim('-');
    }
}
