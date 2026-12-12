using FleetOps.Models;

namespace FleetOps.Services.Fleet;

public interface IComplaintService
{
    Task<List<DriverComplaint>> GetFilteredAsync(ComplaintStatus? status, int? vehicleId, int? driverId);
    Task<DriverComplaint?> GetByIdAsync(int id);
    Task<bool> SetStatusAsync(int id, ComplaintStatus status, string? resolutionNotes = null);
}
