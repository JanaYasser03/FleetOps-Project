using FleetOps.Data;
using FleetOps.Models;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Services.Fleet;

public class VehicleService : IVehicleService
{
    private readonly ApplicationDbContext _db;

    public VehicleService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<Vehicle>> GetAllAsync(string? search, VehicleStatus? status)
    {
        var query = _db.Vehicles.Include(v => v.Documents).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim();
            query = query.Where(v => v.PlateNumber.Contains(text)
                                  || v.Make.Contains(text)
                                  || v.Model.Contains(text));
        }

        if (status.HasValue)
        {
            query = query.Where(v => v.Status == status.Value);
        }

        return await query.OrderBy(v => v.PlateNumber).ToListAsync();
    }

    public async Task<Vehicle?> GetByIdAsync(int id)
    {
        return await _db.Vehicles
            .Include(v => v.Documents)
            .FirstOrDefaultAsync(v => v.VehicleId == id);
    }

    public async Task<bool> PlateNumberExistsAsync(string plateNumber, int? excludeVehicleId = null)
    {
        var plate = plateNumber.Trim();
        return await _db.Vehicles.AnyAsync(v => v.PlateNumber == plate
                                             && v.VehicleId != excludeVehicleId);
    }

    public async Task CreateAsync(Vehicle vehicle)
    {
        vehicle.PlateNumber = vehicle.PlateNumber.Trim();
        vehicle.CreatedAt = DateTime.UtcNow;

        _db.Vehicles.Add(vehicle);
        await _db.SaveChangesAsync();
    }

    public async Task UpdateAsync(Vehicle vehicle)
    {
        // Load the saved vehicle and copy only the fields the form edits (keeps CreatedAt safe).
        var saved = await _db.Vehicles.FindAsync(vehicle.VehicleId);
        if (saved == null) return;

        saved.PlateNumber = vehicle.PlateNumber.Trim();
        saved.Make = vehicle.Make;
        saved.Model = vehicle.Model;
        saved.Year = vehicle.Year;
        saved.Capacity = vehicle.Capacity;
        saved.FuelType = vehicle.FuelType;
        saved.CurrentMileage = vehicle.CurrentMileage;
        saved.Status = vehicle.Status;

        await _db.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var vehicle = await _db.Vehicles.FindAsync(id);
        if (vehicle == null) return true;   // already gone

        try
        {
            _db.Vehicles.Remove(vehicle);
            await _db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException)
        {
            // Deliveries, maintenance, fuel or expense records still point to this vehicle.
            _db.Entry(vehicle).State = EntityState.Unchanged;
            return false;
        }
    }

    public async Task<List<Vehicle>> GetAvailableVehiclesAsync(decimal requiredCapacity)
    {
        return await _db.Vehicles
            .Where(v => v.Status == VehicleStatus.Available && v.Capacity >= requiredCapacity)
            .OrderBy(v => v.Capacity)
            .ToListAsync();
    }
}
