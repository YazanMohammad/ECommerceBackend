using ECommerceBackend.Application.DTOs.Orders;

namespace ECommerceBackend.Application.Interfaces;

public interface IAddressService
{
    Task<List<AddressDto>> GetUserAddressesAsync(string userId);
    Task<AddressDto?> GetAddressByIdAsync(int id, string userId);
    Task<AddressDto> CreateAddressAsync(CreateAddressDto dto, string userId);
    Task<AddressDto> UpdateAddressAsync(int id, CreateAddressDto dto, string userId);
    Task DeleteAddressAsync(int id, string userId);
}
