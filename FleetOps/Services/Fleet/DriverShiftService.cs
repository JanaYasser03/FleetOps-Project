using FleetOps.Data;
using FleetOps.Models;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Services.Fleet;

public class DriverShiftService : IDriverShiftService
{
    private readonly ApplicationDbContext _db;

    public DriverShiftService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<DriverShift>> GetAllAsync(int? driverId, ShiftStatus? status)
    {
        var query = _db.DriverShifts.Include(s => s.Driver).AsQueryable();

        if (driverId.HasValue)
        {
            query = query.Where(s => s.DriverId == driverId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(s => s.Status == status.Value);
        }

        return await query.OrderByDescending(s => s.StartTime).ToListAsync();
    }

    public async Task<DriverShift?> GetByIdAsync(int id)
    {
        return await _db.DriverShifts
            .Include(s => s.Driver)
            .FirstOrDefaultAsync(s => s.ShiftId == id);
    }

    public async Task<bool> HasOverlapAsync(int driverId, DateTime start, DateTime end, int? excludeShiftId = null)
    {
        // Two time ranges overlap when each one starts before the other one ends.
        return await _db.DriverShifts.AnyAsync(s => s.DriverId == driverId
                                                 && s.ShiftId != excludeShiftId
                                                 && s.Status != ShiftStatus.Cancelled
                                                 && s.StartTime < end
                                                 && s.EndTime > start);
    }

    public async Task CreateAsync(DriverShift shift)
    {
        _db.DriverShifts.Add(shift);
        await _db.SaveChangesAsync();
    }

    public async Task UpdateAsync(DriverShift shift)
    {
        var saved = await _db.DriverShifts.FindAsync(shift.ShiftId);
        if (saved == null) return;

        saved.DriverId = shift.DriverId;
        saved.StartTime = shift.StartTime;
        saved.EndTime = shift.EndTime;
        saved.Status = shift.Status;

        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var shift = await _db.DriverShifts.FindAsync(id);
        if (shift == null) return;

        _db.DriverShifts.Remove(shift);
        await _db.SaveChangesAsync();
    }
}
