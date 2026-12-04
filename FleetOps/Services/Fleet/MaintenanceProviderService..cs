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
            query = query.Where(p => p.ProviderName.Contains(text)
                                  || p.PhoneNumber.Contains(text));
        }

        return await query.OrderBy(p => p.ProviderName).ToListAsync();
    }

    public async Task<MaintenanceProvider?> GetByIdAsync(int id)
    {
        return await _db.MaintenanceProviders.FindAsync(id);
    }

    public async Task CreateAsync(MaintenanceProvider provider)
    {
        _db.MaintenanceProviders.Add(provider);
        await _db.SaveChangesAsync();
    }

    public async Task UpdateAsync(MaintenanceProvider provider)
    {
        var saved = await _db.MaintenanceProviders.FindAsync(provider.MaintenanceProviderId);
        if (saved == null) return;

        saved.ProviderName = provider.ProviderName;
        saved.PhoneNumber = provider.PhoneNumber;
        saved.Email = provider.Email;
        saved.Address = provider.Address;

        await _db.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var provider = await _db.MaintenanceProviders.FindAsync(id);
        if (provider == null) return true;

        var inUse = await _db.MaintenanceRecords.AnyAsync(m => m.MaintenanceProviderId == id);
        if (inUse) return false;

        _db.MaintenanceProviders.Remove(provider);
        await _db.SaveChangesAsync();
        return true;
    }
}