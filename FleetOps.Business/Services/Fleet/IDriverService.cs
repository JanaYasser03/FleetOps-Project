using FleetOps.Models;

namespace FleetOps.Services.Fleet;

public interface IDriverService
{
    Task<List<Driver>> GetAllAsync(string? search, EmploymentStatus? status);
    Task<Driver?> GetByIdAsync(int id);
    Task<bool> LicenseNumberExistsAsync(string licenseNumber, int? excludeDriverId = null);
    Task<bool> UserAlreadyLinkedAsync(string userId, int? excludeDriverId = null);

    /// <summary>Login accounts that are not linked to a driver yet (plus the current driver's own account when editing).</summary>
    Task<List<ApplicationUser>> GetUnlinkedUserAccountsAsync(string? includeUserId = null);

    Task CreateAsync(Driver driver);
    Task UpdateAsync(Driver driver);

    /// <summary>Returns false when the driver cannot be deleted because other records still use them.</summary>
    Task<bool> DeleteAsync(int id);

    /// <summary>
    /// Used by the recommendation / assignment features.
    /// A driver is available for a time window when they are Active, have a valid licence
    /// for that window, and have a shift (not cancelled) that covers the whole window.
    /// Overlapping deliveries are checked by the delivery feature, not here.
    /// </summary>
    Task<List<Driver>> GetAvailableDriversAsync(DateTime start, DateTime end);

    /// <summary>Licences that are already expired or expire within the next N days (for the dashboard).</summary>
    Task<List<Driver>> GetLicensesExpiringAsync(int withinDays);

    /// <summary>Most recent deliveries this driver was assigned to, newest first (assignment history).</summary>
    Task<List<DeliveryAssignment>> GetAssignmentHistoryAsync(int driverId, int take = 15);

    /// <summary>All-time delivery record and open issues for one driver.</summary>
    Task<DriverPerformanceSummary> GetPerformanceAsync(int driverId);
}
