using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Services.Customers;

public class CustomerService : ICustomerService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public CustomerService(ApplicationDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    public async Task<List<Customer>> GetAllAsync(string? search)
    {
        var query = _db.Customers.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim();
            query = query.Where(c => c.FullName.Contains(text)
                || c.PhoneNumber.Contains(text)
                || (c.Email != null && c.Email.Contains(text)));
        }

        return await query.OrderBy(c => c.FullName).ToListAsync();
    }

    public async Task<Customer?> GetByIdAsync(int id)
        => await _db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.CustomerId == id);

    public async Task<List<Delivery>?> GetDeliveriesAsync(int customerId)
    {
        if (!await _db.Customers.AnyAsync(c => c.CustomerId == customerId)) return null;

        return await _db.Deliveries.AsNoTracking()
            .Where(d => d.CustomerId == customerId)
            .OrderByDescending(d => d.ScheduledDate)
            .ToListAsync();
    }

    public async Task<bool> PhoneExistsAsync(string phone, int? excludeCustomerId = null)
    {
        var trimmed = phone.Trim();
        return await _db.Customers.AnyAsync(c => c.PhoneNumber == trimmed && c.CustomerId != excludeCustomerId);
    }

    public async Task<(bool Succeeded, List<string> Errors, Customer? Customer)> CreateAsync(
        string fullName, string phoneNumber, string? email, string address, string? password)
    {
        var phone = phoneNumber.Trim();
        var cleanEmail = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
        string? appUserId = null;

        if (!string.IsNullOrWhiteSpace(password))
        {
            var user = new ApplicationUser
            {
                UserName = cleanEmail,
                Email = cleanEmail,
                FullName = fullName.Trim(),
                PhoneNumber = phone,
                EmailConfirmed = true,
                IsActive = true,
                MustChangePassword = true,
                AccountType = AccountType.Customer
            };

            var created = await _users.CreateAsync(user, password);
            if (!created.Succeeded)
                return (false, created.Errors.Select(e => e.Description).ToList(), null);

            var roleRes = await _users.AddToRoleAsync(user, FleetRoles.Customer);
            if (!roleRes.Succeeded)
            {
                await _users.DeleteAsync(user);
                return (false, roleRes.Errors.Select(e => e.Description).ToList(), null);
            }

            appUserId = user.Id;
        }

        var customer = new Customer
        {
            FullName = fullName.Trim(),
            PhoneNumber = phone,
            Email = cleanEmail,
            Address = address.Trim(),
            ApplicationUserId = appUserId,
            CreatedAt = DateTime.UtcNow
        };

        try
        {
            _db.Customers.Add(customer);
            await _db.SaveChangesAsync();
            return (true, new List<string>(), customer);
        }
        catch
        {
            if (appUserId is not null)
            {
                var u = await _users.FindByIdAsync(appUserId);
                if (u is not null) await _users.DeleteAsync(u);
            }
            throw;
        }
    }

    public async Task RegisterCustomerRecordAsync(
        string fullName, string email, string phoneNumber, string address, string userId)
    {
        _db.Customers.Add(new Customer
        {
            FullName = fullName.Trim(),
            Email = email.Trim(),
            PhoneNumber = phoneNumber.Trim(),
            Address = address.Trim(),
            ApplicationUserId = userId
        });
        await _db.SaveChangesAsync();
    }

    public async Task<(bool Found, bool PhoneConflict, Customer? Customer)> UpdateAsync(
        int id, string fullName, string phoneNumber, string? email, string address)
    {
        var customer = await _db.Customers.FindAsync(id);
        if (customer is null) return (false, false, null);

        var phone = phoneNumber.Trim();
        if (await _db.Customers.AnyAsync(c => c.CustomerId != id && c.PhoneNumber == phone))
            return (true, true, null);

        customer.FullName = fullName.Trim();
        customer.PhoneNumber = phone;
        customer.Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
        customer.Address = address.Trim();

        await _db.SaveChangesAsync();
        return (true, false, customer);
    }

    public async Task<(bool Found, bool HasDeliveries)> DeleteAsync(int id)
    {
        var customer = await _db.Customers.FindAsync(id);
        if (customer is null) return (false, false);

        if (await _db.Deliveries.AnyAsync(d => d.CustomerId == id))
            return (true, true);

        _db.Customers.Remove(customer);
        await _db.SaveChangesAsync();
        return (true, false);
    }
}
