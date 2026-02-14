using ECommerceBackend.Application.Common;
using ECommerceBackend.Application.DTOs.Products;
using ECommerceBackend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceBackend.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService) => _productService = productService;

    [HttpGet]
    [ResponseCache(Duration = 60, VaryByQueryKeys = ["*"])]
    public async Task<ActionResult<ApiResponse<PagedResult<ProductDto>>>> GetProducts(
        [FromQuery] ProductQueryParameters parameters)
    {
        var result = await _productService.GetProductsAsync(parameters);
        return Ok(ApiResponse<PagedResult<ProductDto>>.SuccessResponse(result));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<ProductDetailDto>>> GetProduct(int id)
    {
        var result = await _productService.GetProductByIdAsync(id);
        if (result == null) return NotFound(ApiResponse<ProductDetailDto>.FailResponse("Product not found."));
        return Ok(ApiResponse<ProductDetailDto>.SuccessResponse(result));
    }

    [HttpGet("slug/{slug}")]
    public async Task<ActionResult<ApiResponse<ProductDetailDto>>> GetProductBySlug(string slug)
    {
        var result = await _productService.GetProductBySlugAsync(slug);
        if (result == null) return NotFound(ApiResponse<ProductDetailDto>.FailResponse("Product not found."));
        return Ok(ApiResponse<ProductDetailDto>.SuccessResponse(result));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<ActionResult<ApiResponse<ProductDto>>> CreateProduct(CreateProductDto dto)
    {
        var result = await _productService.CreateProductAsync(dto);
        return CreatedAtAction(nameof(GetProduct), new { id = result.Id },
            ApiResponse<ProductDto>.SuccessResponse(result, "Product created."));
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<ProductDto>>> UpdateProduct(int id, UpdateProductDto dto)
    {
        var result = await _productService.UpdateProductAsync(id, dto);
        return Ok(ApiResponse<ProductDto>.SuccessResponse(result, "Product updated."));
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<ActionResult<ApiResponse<string>>> DeleteProduct(int id)
    {
        await _productService.DeleteProductAsync(id);
        return Ok(ApiResponse<string>.SuccessResponse("Product deleted."));
    }
}
