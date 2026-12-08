using AutoMapper;
using ECommerceBackend.Application.DTOs.Products;
using ECommerceBackend.Application.Mappings;
using ECommerceBackend.Domain.Entities;
using Xunit;

namespace ECommerceBackend.Infrastructure.Tests;

public class CatalogMappingTests
{
    [Fact]
    public void Recursive_category_mapping_has_a_bounded_depth()
    {
        var root = new Category { Id = 1, Name = "Root" };
        var current = root;
        for (var id = 2; id <= 64; id++)
        {
            var child = new Category { Id = id, Name = "Fixture category", ParentCategory = current };
            current.SubCategories.Add(child);
            current = child;
        }
        var mapper = new MapperConfiguration(config => config.AddProfile<MappingProfiles>()).CreateMapper();
        var mapped = mapper.Map<ECommerceBackend.Application.DTOs.Categories.CategoryTreeDto>(root);
        var depth = 0;
        while (mapped != null && depth <= 64)
        {
            depth++;
            mapped = mapped.SubCategories.SingleOrDefault();
        }
        Assert.InRange(depth, 1, 16);
    }

    [Fact]
    public void Pending_reviews_do_not_break_catalog_rating_mapping()
    {
        var product = new Product { Name = "Fixture product", Category = new Category { Name = "Fixture category" } };
        product.Reviews.Add(new Review { Rating = 5, IsApproved = false });
        var mapper = new MapperConfiguration(config => config.AddProfile<MappingProfiles>()).CreateMapper();
        var summary = mapper.Map<ProductDto>(product);
        var detail = mapper.Map<ProductDetailDto>(product);
        Assert.Equal(0, summary.AverageRating);
        Assert.Equal(0, summary.ReviewCount);
        Assert.Equal(0, detail.AverageRating);
        Assert.Equal(0, detail.ReviewCount);
    }
}
