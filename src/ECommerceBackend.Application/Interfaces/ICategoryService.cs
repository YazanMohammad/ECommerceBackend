using ECommerceBackend.Application.DTOs.Categories;

namespace ECommerceBackend.Application.Interfaces;

public interface ICategoryService
{
    Task<List<CategoryTreeDto>> GetCategoryTreeAsync();
    Task<List<CategoryDto>> GetAllCategoriesAsync();
    Task<CategoryDto?> GetCategoryByIdAsync(int id);
    Task<CategoryDto> CreateCategoryAsync(CreateCategoryDto dto);
    Task<CategoryDto> UpdateCategoryAsync(int id, UpdateCategoryDto dto);
    Task DeleteCategoryAsync(int id);
}
