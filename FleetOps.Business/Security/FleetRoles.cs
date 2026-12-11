namespace FleetOps.Security;

public static class FleetRoles
{
    public const string Admin = "Admin";

    public const string FleetManager = "FleetManager";

    public const string Dispatcher = "Dispatcher";

	public const string Driver = "Driver";

	public const string Customer = "Customer";

	public const string StaffRoles = Admin + "," + FleetManager + "," + Dispatcher;
}
