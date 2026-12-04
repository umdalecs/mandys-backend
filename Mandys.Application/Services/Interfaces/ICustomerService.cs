using Mandys.Application.DTOs;

namespace Mandys.Application.Services.Interfaces;

public interface ICustomerService
{
    Task<PagedCustomersResponse> GetCustomersAsync(int page, int pageSize, string? search, string? email, string? orderBy);

    Task<CustomerResponse> GetByIdAsync(int id);

    Task<CustomerResponse> GetByEmailAsync(string email);

    Task<CustomerResponse> RegisterAsync(RegisterCustomerRequest request);

    Task<CustomerResponse> UpdateAsync(int id, UpdateCustomerRequest request);

    Task DeleteAsync(int id);
}
