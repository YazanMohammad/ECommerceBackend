using ECommerceBackend.Application.Common;
using ECommerceBackend.Application.DTOs.Categories;
using ECommerceBackend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceBackend.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CategoriesController : ControllerBase
{
    private readonly ICategoryService _categoryService;

    public CategoriesController(ICategoryService categoryService) => _categoryService = categoryService;

    [HttpGet("tree")]
    [ResponseCache(Duration = 300)]
    public async Task<ActionResult<ApiResponse<List<CategoryTreeDto>>>> GetCategoryTree()
    {
        var result = await _categoryService.GetCategoryTreeAsync();
        return Ok(ApiResponse<List<CategoryTreeDto>>.SuccessResponse(result));
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<CategoryDto>>>> GetAll()
    {
        var result = await _categoryService.GetAllCategoriesAsync();
        return Ok(ApiResponse<List<CategoryDto>>.SuccessResponse(result));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<CategoryDto>>> GetCategory(int id)
    {
        var result = await _categoryService.GetCategoryByIdAsync(id);
        if (result == null) return NotFound(ApiResponse<CategoryDto>.FailResponse("Category not found."));
        return Ok(ApiResponse<CategoryDto>.SuccessResponse(result));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<ActionResult<ApiResponse<CategoryDto>>> CreateCategory(CreateCategoryDto dto)
    {
        var result = await _categoryService.CreateCategoryAsync(dto);
        return CreatedAtAction(nameof(GetCategory), new { id = result.Id },
            ApiResponse<CategoryDto>.SuccessResponse(result, "Category created."));
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<CategoryDto>>> UpdateCategory(int id, UpdateCategoryDto dto)
    {
        var result = await _categoryService.UpdateCategoryAsync(id, dto);
        return Ok(ApiResponse<CategoryDto>.SuccessResponse(result, "Category updated."));
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<ActionResult<ApiResponse<string>>> DeleteCategory(int id)
    {
        await _categoryService.DeleteCategoryAsync(id);
        return Ok(ApiResponse<string>.SuccessResponse("Category deleted."));
    }
}
