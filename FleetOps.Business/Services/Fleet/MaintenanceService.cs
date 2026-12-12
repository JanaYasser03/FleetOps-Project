using FleetOps.Data;
using FleetOps.Models;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Services.Fleet;

public class MaintenanceService : IMaintenanceService
{
    private readonly ApplicationDbContext _db;

    public MaintenanceService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<MaintenanceRecord>> GetAllAsync(string? search, MaintenanceStatus? status)
    {
        var query = _db.MaintenanceRecords
            .Include(m => m.Vehicle)
            .Include(m => m.Provider)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim();
            query = query.Where(m => (m.Description != null && m.Description.Contains(text))
                                  || m.Vehicle!.PlateNumber.Contains(text)
                                  || m.Provider!.Name.Contains(text));
        }

        if (status.HasValue)
        {
            query = query.Where(m => m.Status == status.Value);
        }

        return await query.OrderByDescending(m => m.ScheduledDate).ToListAsync();
    }

    public async Task<List<MaintenanceRecord>> GetFilteredAsync(int? vehicleId, MaintenanceStatus? status)
    {
        var query = _db.MaintenanceRecords.AsNoTracking().AsQueryable();
        if (vehicleId != null) query = query.Where(r => r.VehicleId == vehicleId);
        if (status != null) query = query.Where(r => r.Status == status);
        return await query.OrderByDescending(r => r.ScheduledDate).ToListAsync();
    }

    public async Task<MaintenanceRecord?> GetByIdAsync(int id)
    {
        return await _db.MaintenanceRecords
            .Include(m => m.Vehicle)
            .Include(m => m.Provider)
            .FirstOrDefaultAsync(m => m.MaintenanceRecordId == id);
    }

    public async Task<List<MaintenanceProvider>> GetActiveProvidersAsync()
    {
        return await _db.MaintenanceProviders.AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.Name)
            .ToListAsync();
    }

    public async Task<(bool VehicleExists, bool ProviderExists)> ValidateReferencesAsync(int vehicleId, int providerId)
    {
        var vehicleExists = await _db.Vehicles.AnyAsync(v => v.VehicleId == vehicleId);
        var providerExists = await _db.MaintenanceProviders.AnyAsync(p => p.ProviderId == providerId);
        return (vehicleExists, providerExists);
    }

    public async Task CreateAsync(MaintenanceRecord record)
    {
        _db.MaintenanceRecords.Add(record);
        await _db.SaveChangesAsync();
    }

    public async Task<bool> UpdateIfExistsAsync(int id, MaintenanceRecord input)
    {
        var saved = await _db.MaintenanceRecords.FindAsync(id);
        if (saved == null) return false;

        saved.VehicleId = input.VehicleId;
        saved.ProviderId = input.ProviderId;
        saved.MaintenanceType = input.MaintenanceType;
        saved.Description = input.Description;
        saved.ScheduledDate = input.ScheduledDate;
        saved.CompletionDate = input.CompletionDate;
        saved.Cost = input.Cost;
        saved.Status = input.Status;

        await _db.SaveChangesAsync();
        return true;
    }

    public async Task UpdateAsync(MaintenanceRecord record)
    {
        var saved = await _db.MaintenanceRecords.FindAsync(record.MaintenanceRecordId);
        if (saved == null) return;

        saved.VehicleId = record.VehicleId;
        saved.ProviderId = record.ProviderId;
        saved.MaintenanceType = record.MaintenanceType;
        saved.Description = record.Description;
        saved.ScheduledDate = record.ScheduledDate;
        saved.CompletionDate = record.CompletionDate;
        saved.Cost = record.Cost;
        saved.Status = record.Status;

        await _db.SaveChangesAsync();
    }

    public async Task<bool> DeleteIfExistsAsync(int id)
    {
        var record = await _db.MaintenanceRecords.FindAsync(id);
        if (record == null) return false;

        _db.MaintenanceRecords.Remove(record);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task DeleteAsync(int id)
    {
        var record = await _db.MaintenanceRecords.FindAsync(id);
        if (record == null) return;

        _db.MaintenanceRecords.Remove(record);
        await _db.SaveChangesAsync();
    }
}