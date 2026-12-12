using FleetOps.Business.Dtos;

namespace FleetOps.Services.Accounts;

public record EmployeeCreationResult(
    bool Succeeded,
    string? UserId,
    string? GeneratedPassword,
    List<string> Errors);

public interface IEmployeeService
{
    /// <summary>Creates the login account (temporary password, must change at first login) and, for drivers, the Driver record, in one transaction.</summary>
    Task<EmployeeCreationResult> CreateAsync(CreateAccountRequest model);
}