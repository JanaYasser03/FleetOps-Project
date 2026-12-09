namespace FleetOps.Models;

/// <summary>
/// What kind of account this is. The Identity role decides what the account is allowed
/// to do; the account type decides which dashboard the account lands on after login
/// (see AccountController.Login and Security/DashboardRoutes.cs).
/// </summary>
public enum AccountType
{
    /// <summary>Admin, FleetManager or Dispatcher: an employee of the company.</summary>
    Staff,

    /// <summary>A driver login, linked to one row in the Drivers table.</summary>
    Driver,

    /// <summary>A customer login, linked to one row in the Customers table.</summary>
    Customer
}
