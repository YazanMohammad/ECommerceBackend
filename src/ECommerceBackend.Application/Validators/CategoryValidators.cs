using ECommerceBackend.Application.DTOs.Categories;
using FluentValidation;

namespace ECommerceBackend.Application.Validators;

public class CreateCategoryValidator : AbstractValidator<CreateCategoryDto>
{
    public CreateCategoryValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
    }
}
