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
            .Include(m => m.MaintenanceProvider)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim();
            query = query.Where(m => m.MaintenanceType.Contains(text)
                                  || m.Vehicle!.PlateNumber.Contains(text)
                                  || m.MaintenanceProvider!.ProviderName.Contains(text));
        }

        if (status.HasValue)
        {
            query = query.Where(m => m.Status == status.Value);
        }

        return await query.OrderByDescending(m => m.ScheduledDate).ToListAsync();
    }

    public async Task<MaintenanceRecord?> GetByIdAsync(int id)
    {
        return await _db.MaintenanceRecords
            .Include(m => m.Vehicle)
            .Include(m => m.MaintenanceProvider)
            .FirstOrDefaultAsync(m => m.MaintenanceId == id);
    }

    public async Task CreateAsync(MaintenanceRecord record)
    {
        _db.MaintenanceRecords.Add(record);
        await _db.SaveChangesAsync();
    }

    public async Task UpdateAsync(MaintenanceRecord record)
    {
        var saved = await _db.MaintenanceRecords.FindAsync(record.MaintenanceId);
        if (saved == null) return;

        saved.VehicleId = record.VehicleId;
        saved.MaintenanceProviderId = record.MaintenanceProviderId;
        saved.MaintenanceType = record.MaintenanceType;
        saved.Description = record.Description;
        saved.ScheduledDate = record.ScheduledDate;
        saved.CompletedDate = record.CompletedDate;
        saved.NextMaintenanceDate = record.NextMaintenanceDate;
        saved.Cost = record.Cost;
        saved.Status = record.Status;

        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var record = await _db.MaintenanceRecords.FindAsync(id);
        if (record == null) return;

        _db.MaintenanceRecords.Remove(record);
        await _db.SaveChangesAsync();
    }
}