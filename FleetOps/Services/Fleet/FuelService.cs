using FleetOps.Data;
using FleetOps.Models;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Services.Fleet;

public class FuelService : IFuelService
{
    private readonly ApplicationDbContext _db;

    public FuelService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<FuelRecord>> GetAllAsync(string? search)
    {
        var query = _db.FuelRecords
            .Include(f => f.Vehicle)
            .Include(f => f.Driver)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim();
            query = query.Where(f => f.Vehicle!.PlateNumber.Contains(text)
                                  || (f.FuelStation != null && f.FuelStation.Contains(text))
                                  || (f.Driver != null && f.Driver.FullName.Contains(text)));
        }

        return await query.OrderByDescending(f => f.FuelDate).ToListAsync();
    }

    public async Task<FuelRecord?> GetByIdAsync(int id)
    {
        return await _db.FuelRecords
            .Include(f => f.Vehicle)
            .Include(f => f.Driver)
            .FirstOrDefaultAsync(f => f.FuelRecordId == id);
    }

    public async Task CreateAsync(FuelRecord record)
    {
        _db.FuelRecords.Add(record);
        await _db.SaveChangesAsync();
    }

    public async Task UpdateAsync(FuelRecord record)
    {
        var saved = await _db.FuelRecords.FindAsync(record.FuelRecordId);
        if (saved == null) return;

        saved.VehicleId = record.VehicleId;
        saved.DriverId = record.DriverId;
        saved.DeliveryId = record.DeliveryId;
        saved.FuelDate = record.FuelDate;
        saved.Quantity = record.Quantity;
        saved.Cost = record.Cost;
        saved.MileageAtRefuel = record.MileageAtRefuel;
        saved.FuelStation = record.FuelStation;

        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var record = await _db.FuelRecords.FindAsync(id);
        if (record == null) return;

        _db.FuelRecords.Remove(record);
        await _db.SaveChangesAsync();
    }
}