using FleetOps.Data;
using FleetOps.Models;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Services.Fleet;

public class DriverService : IDriverService
{
    private readonly ApplicationDbContext _db;

    public DriverService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<Driver>> GetAllAsync(string? search, EmploymentStatus? status)
    {
        var query = _db.Drivers.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim();
            query = query.Where(d => d.FullName.Contains(text)
                                  || d.LicenseNumber.Contains(text)
                                  || d.PhoneNumber.Contains(text));
        }

        if (status.HasValue)
        {
            query = query.Where(d => d.EmploymentStatus == status.Value);
        }

        return await query.OrderBy(d => d.FullName).ToListAsync();
    }

    public async Task<Driver?> GetByIdAsync(int id)
    {
        return await _db.Drivers
            .Include(d => d.Shifts)
            .FirstOrDefaultAsync(d => d.DriverId == id);
    }

    public async Task<bool> LicenseNumberExistsAsync(string licenseNumber, int? excludeDriverId = null)
    {
        var license = licenseNumber.Trim();
        return await _db.Drivers.AnyAsync(d => d.LicenseNumber == license
                                            && d.DriverId != excludeDriverId);
    }

    public async Task<bool> UserAlreadyLinkedAsync(string userId, int? excludeDriverId = null)
    {
        return await _db.Drivers.AnyAsync(d => d.ApplicationUserId == userId
                                            && d.DriverId != excludeDriverId);
    }

    public async Task<List<ApplicationUser>> GetUnlinkedUserAccountsAsync(string? includeUserId = null)
    {
        var linkedUserIds = _db.Drivers.Select(d => d.ApplicationUserId);

        return await _db.Users
            .Where(u => !linkedUserIds.Contains(u.Id) || u.Id == includeUserId)
            .OrderBy(u => u.FullName)
            .ToListAsync();
    }

    public async Task CreateAsync(Driver driver)
    {
        driver.LicenseNumber = driver.LicenseNumber.Trim();
        driver.CreatedAt = DateTime.UtcNow;

        _db.Drivers.Add(driver);
        await _db.SaveChangesAsync();
    }

    public async Task UpdateAsync(Driver driver)
    {
        // Load the saved driver and copy only the fields the form edits (keeps CreatedAt safe).
        var saved = await _db.Drivers.FindAsync(driver.DriverId);
        if (saved == null) return;

        saved.ApplicationUserId = driver.ApplicationUserId;
        saved.FullName = driver.FullName;
        saved.PhoneNumber = driver.PhoneNumber;
        saved.Email = driver.Email;
        saved.LicenseNumber = driver.LicenseNumber.Trim();
        saved.LicenseExpiryDate = driver.LicenseExpiryDate;
        saved.EmploymentStatus = driver.EmploymentStatus;

        await _db.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var driver = await _db.Drivers.FindAsync(id);
        if (driver == null) return true;   // already gone

        try
        {
            _db.Drivers.Remove(driver);
            await _db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException)
        {
            // Deliveries, fuel or expense records still point to this driver.
            _db.Entry(driver).State = EntityState.Unchanged;
            return false;
        }
    }

    public async Task<List<Driver>> GetAvailableDriversAsync(DateTime start, DateTime end)
    {
        var licenceMustBeValidUntil = DateOnly.FromDateTime(end);

        return await _db.Drivers
            .Where(d => d.EmploymentStatus == EmploymentStatus.Active
                     && d.LicenseExpiryDate >= licenceMustBeValidUntil
                     && d.Shifts.Any(s => s.Status != ShiftStatus.Cancelled
                                       && s.StartTime <= start
                                       && s.EndTime >= end))
            .OrderBy(d => d.FullName)
            .ToListAsync();
    }

    public async Task<List<Driver>> GetLicensesExpiringAsync(int withinDays)
    {
        var limit = FleetRules.Today.AddDays(withinDays);

        return await _db.Drivers
            .Where(d => d.LicenseExpiryDate <= limit)
            .OrderBy(d => d.LicenseExpiryDate)
            .ToListAsync();
    }
}
