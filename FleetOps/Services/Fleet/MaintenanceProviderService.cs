using FleetOps.Data;
using FleetOps.Models;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Services.Fleet;

public class MaintenanceProviderService : IMaintenanceProviderService
{
    private readonly ApplicationDbContext _db;

    public MaintenanceProviderService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<MaintenanceProvider>> GetAllAsync(string? search)
    {
        var query = _db.MaintenanceProviders.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim();
            query = query.Where(p => p.Name.Contains(text)
                                  || p.PhoneNumber.Contains(text));
        }

        return await query.OrderBy(p => p.Name).ToListAsync();
    }

    public async Task<MaintenanceProvider?> GetByIdAsync(int id)
    {
        return await _db.MaintenanceProviders.FindAsync(id);
    }

    public async Task CreateAsync(MaintenanceProvider provider)
    {
        provider.CreatedAt = DateTime.UtcNow;

        _db.MaintenanceProviders.Add(provider);
        await _db.SaveChangesAsync();
    }

    public async Task UpdateAsync(MaintenanceProvider provider)
    {
        var saved = await _db.MaintenanceProviders.FindAsync(provider.ProviderId);
        if (saved == null) return;

        saved.Name = provider.Name;
        saved.ContactPerson = provider.ContactPerson;
        saved.PhoneNumber = provider.PhoneNumber;
        saved.Email = provider.Email;
        saved.Address = provider.Address;
        saved.IsActive = provider.IsActive;

        await _db.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var provider = await _db.MaintenanceProviders.FindAsync(id);
        if (provider == null) return true;

        var inUse = await _db.MaintenanceRecords.AnyAsync(m => m.ProviderId == id);
        if (inUse) return false;

        _db.MaintenanceProviders.Remove(provider);
        await _db.SaveChangesAsync();
        return true;
    }
}