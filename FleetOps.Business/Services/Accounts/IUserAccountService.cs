namespace FleetOps.Services.Accounts;

public interface IUserAccountService
{
    Task<ILookup<string, string>> GetUserRolesLookupAsync();
    Task SyncDriverContactAsync(string userId, string fullName, string? phoneNumber);
}
