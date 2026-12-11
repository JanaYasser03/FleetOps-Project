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

    public async Task<MaintenanceRecord?> GetByIdAsync(int id)
    {
        return await _db.MaintenanceRecords
            .Include(m => m.Vehicle)
            .Include(m => m.Provider)
            .FirstOrDefaultAsync(m => m.MaintenanceRecordId == id);
    }

    public async Task CreateAsync(MaintenanceRecord record)
    {
        _db.MaintenanceRecords.Add(record);
        await _db.SaveChangesAsync();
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

    public async Task DeleteAsync(int id)
    {
        var record = await _db.MaintenanceRecords.FindAsync(id);
        if (record == null) return;

        _db.MaintenanceRecords.Remove(record);
        await _db.SaveChangesAsync();
    }
}