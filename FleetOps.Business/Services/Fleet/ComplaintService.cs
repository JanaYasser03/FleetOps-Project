using FleetOps.Data;
using FleetOps.Models;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Services.Fleet;

public class ComplaintService : IComplaintService
{
    private readonly ApplicationDbContext _db;
    public ComplaintService(ApplicationDbContext db) => _db = db;

    public async Task<List<DriverComplaint>> GetFilteredAsync(
        ComplaintStatus? status, int? vehicleId, int? driverId)
    {
        var query = _db.DriverComplaints.AsNoTracking()
            .Include(c => c.Vehicle)
            .Include(c => c.Driver)
            .AsQueryable();
        if (status.HasValue) query = query.Where(c => c.Status == status.Value);
        if (vehicleId.HasValue) query = query.Where(c => c.VehicleId == vehicleId);
        if (driverId.HasValue) query = query.Where(c => c.DriverId == driverId);

        return await query.OrderByDescending(c => c.CreatedAt).ToListAsync();
    }

    public async Task<DriverComplaint?> GetByIdAsync(int id)
    {
        return await _db.DriverComplaints.AsNoTracking()
            .Include(x => x.Vehicle)
            .FirstOrDefaultAsync(x => x.ComplaintId == id);
    }

    public async Task<bool> SetStatusAsync(int id, ComplaintStatus status, string? resolutionNotes = null)
    {
        var complaint = await _db.DriverComplaints.FindAsync(id);
        if (complaint is null) return false;

        complaint.Status = status;

        // Only replace the notes when new ones were typed, so changing the status alone never wipes them.
        if (resolutionNotes is not null)
        {
            var trimmed = resolutionNotes.Trim();
            complaint.ResolutionNotes = trimmed.Length == 0 ? complaint.ResolutionNotes : trimmed;
        }

        await _db.SaveChangesAsync();
        return true;
    }
}
