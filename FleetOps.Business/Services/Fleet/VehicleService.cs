using FleetOps.Data;
using FleetOps.Helpers;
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

    public async Task<List<Vehicle>> GetAvailableVehiclesAsync(decimal requiredCapacity, DateOnly asOf)
    {
        // The documents only have to be valid on the day the delivery happens, not today.
        var today = asOf;

        // Same rule as Vehicle.ExpiredRequiredDocuments, written so EF Core can turn it into SQL:
        // "has an Insurance document, but none of them is still valid" => blocked (same for Registration).
        return await _db.Vehicles
            .Where(v => v.Status == VehicleStatus.Available && v.Capacity >= requiredCapacity)
            .Where(v => !(v.Documents.Any(d => d.DocumentType == DocumentType.Insurance)
                          && !v.Documents.Any(d => d.DocumentType == DocumentType.Insurance && d.ExpiryDate >= today)))
            .Where(v => !(v.Documents.Any(d => d.DocumentType == DocumentType.Registration)
                          && !v.Documents.Any(d => d.DocumentType == DocumentType.Registration && d.ExpiryDate >= today)))
            .OrderBy(v => v.Capacity)
            .ToListAsync();
    }

    public async Task<List<DeliveryAssignment>> GetAssignmentHistoryAsync(int vehicleId, int take = 15)
    {
        return await _db.DeliveryAssignments
            .AsNoTracking()
            .Include(a => a.Delivery)
            .Include(a => a.Driver)
            .Where(a => a.VehicleId == vehicleId)
            .OrderByDescending(a => a.AssignedAt)
            .Take(take)
            .ToListAsync();
    }

    public async Task<string?> GetAssignmentBlockReasonAsync(int vehicleId)
    {
        var vehicle = await GetByIdAsync(vehicleId);
        if (vehicle == null) return "Vehicle not found.";

        if (vehicle.Status != VehicleStatus.Available)
            return $"Vehicle is \"{vehicle.Status.GetDisplayName()}\".";

        var expired = vehicle.ExpiredRequiredDocuments.ToList();
        if (expired.Count > 0)
            return "Expired " + string.Join(" and ", expired.Select(t => t.GetDisplayName().ToLower())) + ".";

        return null;   // OK to assign
    }
}
