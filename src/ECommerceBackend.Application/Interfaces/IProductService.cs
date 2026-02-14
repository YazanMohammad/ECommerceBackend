using ECommerceBackend.Application.Common;
using ECommerceBackend.Application.DTOs.Products;

namespace ECommerceBackend.Application.Interfaces;

public interface IProductService
{
    Task<PagedResult<ProductDto>> GetProductsAsync(ProductQueryParameters parameters);
    Task<ProductDetailDto?> GetProductByIdAsync(int id);
    Task<ProductDetailDto?> GetProductBySlugAsync(string slug);
    Task<ProductDto> CreateProductAsync(CreateProductDto dto);
    Task<ProductDto> UpdateProductAsync(int id, UpdateProductDto dto);
    Task DeleteProductAsync(int id);
}
