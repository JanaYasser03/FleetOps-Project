namespace FleetOps.Security;

public static class FleetRoles
{
	public const string Admin = "Admin";

	public const string FleetManager = "FleetManager";

	public const string Dispatcher = "Dispatcher";

	public const string Driver = "Driver";

	/// <summary>A customer who logs in to see their own deliveries.</summary>
	public const string Customer = "Customer";
}
