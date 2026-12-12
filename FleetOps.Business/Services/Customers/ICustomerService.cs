using FleetOps.Models;

namespace FleetOps.Services.Customers;

public interface ICustomerService
{
    Task<List<Customer>> GetAllAsync(string? search);
    Task<Customer?> GetByIdAsync(int id);
    Task<List<Delivery>?> GetDeliveriesAsync(int customerId);
    Task<bool> PhoneExistsAsync(string phone, int? excludeCustomerId = null);
    Task<(bool Succeeded, List<string> Errors, Customer? Customer)> CreateAsync(
        string fullName, string phoneNumber, string? email, string address, string? password);
    Task RegisterCustomerRecordAsync(string fullName, string email, string phoneNumber, string address, string userId);
    Task<(bool Found, bool PhoneConflict, Customer? Customer)> UpdateAsync(
        int id, string fullName, string phoneNumber, string? email, string address);
    Task<(bool Found, bool HasDeliveries)> DeleteAsync(int id);
}
