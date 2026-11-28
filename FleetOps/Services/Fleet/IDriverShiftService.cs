using FleetOps.Models;

namespace FleetOps.Services.Fleet;

public interface IDriverShiftService
{
    Task<List<DriverShift>> GetAllAsync(int? driverId, ShiftStatus? status);
    Task<DriverShift?> GetByIdAsync(int id);

    /// <summary>True when the driver already has another (not cancelled) shift that overlaps this time range.</summary>
    Task<bool> HasOverlapAsync(int driverId, DateTime start, DateTime end, int? excludeShiftId = null);

    Task CreateAsync(DriverShift shift);
    Task UpdateAsync(DriverShift shift);
    Task DeleteAsync(int id);
}
