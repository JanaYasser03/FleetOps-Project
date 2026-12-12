using FleetOps.Data;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Services.Accounts;

public class UserAccountService : IUserAccountService
{
    private readonly ApplicationDbContext _db;
    public UserAccountService(ApplicationDbContext db) => _db = db;

    public async Task<ILookup<string, string>> GetUserRolesLookupAsync()
    {
        var pairs = await (
                from ur in _db.UserRoles
                join r in _db.Roles on ur.RoleId equals r.Id
                select new { ur.UserId, RoleName = r.Name! })
            .ToListAsync();

        return pairs.ToLookup(x => x.UserId, x => x.RoleName);
    }

    public async Task SyncDriverContactAsync(string userId, string fullName, string? phoneNumber)
    {
        var driver = await _db.Drivers.FirstOrDefaultAsync(d => d.ApplicationUserId == userId);
        if (driver is null) return;

        driver.FullName = fullName;
        if (phoneNumber is not null) driver.PhoneNumber = phoneNumber;
        await _db.SaveChangesAsync();
    }
}
