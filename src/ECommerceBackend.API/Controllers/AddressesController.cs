using System.Security.Claims;
using ECommerceBackend.Application.Common;
using ECommerceBackend.Application.DTOs.Orders;
using ECommerceBackend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceBackend.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AddressesController : ControllerBase
{
    private readonly IAddressService _addressService;

    public AddressesController(IAddressService addressService) => _addressService = addressService;

    private string UserId => User.FindFirst(ClaimTypes.NameIdentifier)?.Value!;

    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<AddressDto>>>> GetAddresses()
    {
        var result = await _addressService.GetUserAddressesAsync(UserId);
        return Ok(ApiResponse<List<AddressDto>>.SuccessResponse(result));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<AddressDto>>> GetAddress(int id)
    {
        var result = await _addressService.GetAddressByIdAsync(id, UserId);
        if (result == null) return NotFound(ApiResponse<AddressDto>.FailResponse("Address not found."));
        return Ok(ApiResponse<AddressDto>.SuccessResponse(result));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<AddressDto>>> CreateAddress(CreateAddressDto dto)
    {
        var result = await _addressService.CreateAddressAsync(dto, UserId);
        return CreatedAtAction(nameof(GetAddress), new { id = result.Id },
            ApiResponse<AddressDto>.SuccessResponse(result, "Address created."));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<AddressDto>>> UpdateAddress(int id, CreateAddressDto dto)
    {
        var result = await _addressService.UpdateAddressAsync(id, dto, UserId);
        return Ok(ApiResponse<AddressDto>.SuccessResponse(result, "Address updated."));
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult<ApiResponse<string>>> DeleteAddress(int id)
    {
        await _addressService.DeleteAddressAsync(id, UserId);
        return Ok(ApiResponse<string>.SuccessResponse("Address deleted."));
    }
}
