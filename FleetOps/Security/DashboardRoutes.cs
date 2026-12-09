namespace FleetOps.Security;

/// <summary>
/// Where each account type lands after login, in one place.
///
/// Member 5 builds the real Driver dashboard and the real Customer dashboard. When those
/// pages exist, change the controller names here and nothing else in the project moves.
/// </summary>
public static class DashboardRoutes
{
    public const string StaffController = "Dashboard";
    public const string StaffAction = "Index";

    public const string DriverController = "DriverDashboard";
    public const string DriverAction = "Index";

    public const string CustomerController = "CustomerDashboard";
    public const string CustomerAction = "Index";
}
