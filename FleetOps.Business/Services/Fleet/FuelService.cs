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

    public async Task<List<FuelRecord>> GetFilteredAsync(
        int? vehicleId, int? driverId, DateTime? from, DateTime? to, string? search)
    {
        var query = _db.FuelRecords
            .AsNoTracking()
            .Include(f => f.Vehicle)
            .Include(f => f.Driver)
            .AsQueryable();

        if (vehicleId != null) query = query.Where(f => f.VehicleID == vehicleId);
        if (driverId != null) query = query.Where(f => f.DriverID == driverId);
        if (from != null) query = query.Where(f => f.FuelDate >= from.Value.Date);
        if (to != null) query = query.Where(f => f.FuelDate < to.Value.Date.AddDays(1));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim();
            query = query.Where(f => f.FuelStation.Contains(text) || f.Vehicle!.PlateNumber.Contains(text));
        }

        return await query
            .OrderByDescending(f => f.FuelDate)
            .ThenByDescending(f => f.FuelRecordID)
            .ToListAsync();
    }

    public async Task<FuelRecord?> GetByIdAsync(int id)
    {
        return await _db.FuelRecords
            .Include(f => f.Vehicle)
            .Include(f => f.Driver)
            .FirstOrDefaultAsync(f => f.FuelRecordID == id);
    }

    public async Task<List<FuelSummaryItem>> GetSummaryAsync(DateTime? from, DateTime? to)
    {
        var query = _db.FuelRecords.AsNoTracking().AsQueryable();
        if (from != null) query = query.Where(f => f.FuelDate >= from.Value.Date);
        if (to != null) query = query.Where(f => f.FuelDate < to.Value.Date.AddDays(1));

        var rows = await query
            .GroupBy(f => new { f.VehicleID, f.Vehicle!.PlateNumber })
            .Select(g => new
            {
                g.Key.VehicleID,
                g.Key.PlateNumber,
                Refuels = g.Count(),
                TotalQuantity = g.Sum(f => f.Quantity),
                TotalCost = g.Sum(f => f.Cost)
            })
            .OrderBy(s => s.PlateNumber)
            .ToListAsync();

        return rows
            .Select(s => new FuelSummaryItem(s.VehicleID, s.PlateNumber, s.Refuels, s.TotalQuantity, s.TotalCost))
            .ToList();
    }

    public async Task<(bool VehicleExists, bool DriverExists, bool DeliveryExists)> ValidateReferencesAsync(
        int vehicleId, int driverId, int deliveryId)
    {
        var vehicleExists = await _db.Vehicles.AnyAsync(v => v.VehicleId == vehicleId);
        var driverExists = await _db.Drivers.AnyAsync(d => d.DriverId == driverId);
        var deliveryExists = await _db.Deliveries.AnyAsync(d => d.DeliveryId == deliveryId);
        return (vehicleExists, driverExists, deliveryExists);
    }

    public async Task CreateAsync(FuelRecord record)
    {
        _db.FuelRecords.Add(record);
        await _db.SaveChangesAsync();
    }

    public async Task UpdateAsync(FuelRecord record)
    {
        var saved = await _db.FuelRecords.FindAsync(record.FuelRecordID);
        if (saved == null) return;

        saved.VehicleID = record.VehicleID;
        saved.DriverID = record.DriverID;
        saved.DeliveryID = record.DeliveryID;
        saved.FuelDate = record.FuelDate;
        saved.Quantity = record.Quantity;
        saved.Cost = record.Cost;
        saved.MileageAtRefuel = record.MileageAtRefuel;
        saved.FuelStation = record.FuelStation;

        await _db.SaveChangesAsync();
    }

    public async Task<bool> DeleteIfExistsAsync(int id)
    {
        var record = await _db.FuelRecords.FindAsync(id);
        if (record == null) return false;

        _db.FuelRecords.Remove(record);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task DeleteAsync(int id)
    {
        var record = await _db.FuelRecords.FindAsync(id);
        if (record == null) return;

        _db.FuelRecords.Remove(record);
        await _db.SaveChangesAsync();
    }
}