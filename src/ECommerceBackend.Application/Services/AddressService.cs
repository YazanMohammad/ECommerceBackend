using AutoMapper;
using ECommerceBackend.Application.Common;
using ECommerceBackend.Application.DTOs.Orders;
using ECommerceBackend.Application.Interfaces;
using ECommerceBackend.Domain.Entities;
using ECommerceBackend.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ECommerceBackend.Application.Services;

public class AddressService : IAddressService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public AddressService(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<List<AddressDto>> GetUserAddressesAsync(string userId)
    {
        var addresses = await _unitOfWork.Repository<Address>().Query()
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.IsDefault)
            .ThenByDescending(a => a.CreatedAt)
            .ToListAsync();
        return _mapper.Map<List<AddressDto>>(addresses);
    }

    public async Task<AddressDto?> GetAddressByIdAsync(int id, string userId)
    {
        var address = await _unitOfWork.Repository<Address>().Query()
            .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);
        return address == null ? null : _mapper.Map<AddressDto>(address);
    }

    public async Task<AddressDto> CreateAddressAsync(CreateAddressDto dto, string userId)
    {
        var address = _mapper.Map<Address>(dto);
        address.UserId = userId;

        if (dto.IsDefault)
        {
            var existingDefaults = await _unitOfWork.Repository<Address>().Query()
                .Where(a => a.UserId == userId && a.IsDefault)
                .ToListAsync();
            foreach (var a in existingDefaults) a.IsDefault = false;
        }

        await _unitOfWork.Repository<Address>().AddAsync(address);
        await _unitOfWork.SaveChangesAsync();
        return _mapper.Map<AddressDto>(address);
    }

    public async Task<AddressDto> UpdateAddressAsync(int id, CreateAddressDto dto, string userId)
    {
        var address = await _unitOfWork.Repository<Address>().Query()
            .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId)
            ?? throw new NotFoundException(nameof(Address), id);

        address.FullName = dto.FullName;
        address.Phone = dto.Phone;
        address.AddressLine1 = dto.AddressLine1;
        address.AddressLine2 = dto.AddressLine2;
        address.City = dto.City;
        address.State = dto.State;
        address.PostalCode = dto.PostalCode;
        address.Country = dto.Country;
        address.IsDefault = dto.IsDefault;

        if (dto.IsDefault)
        {
            var others = await _unitOfWork.Repository<Address>().Query()
                .Where(a => a.UserId == userId && a.IsDefault && a.Id != id)
                .ToListAsync();
            foreach (var a in others) a.IsDefault = false;
        }

        await _unitOfWork.SaveChangesAsync();
        return _mapper.Map<AddressDto>(address);
    }

    public async Task DeleteAddressAsync(int id, string userId)
    {
        var address = await _unitOfWork.Repository<Address>().Query()
            .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId)
            ?? throw new NotFoundException(nameof(Address), id);

        await _unitOfWork.Repository<Address>().DeleteAsync(address);
        await _unitOfWork.SaveChangesAsync();
    }
}
