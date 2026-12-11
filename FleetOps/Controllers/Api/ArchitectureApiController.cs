using FleetOps.Data;
using FleetOps.Security;
using FleetOps.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace FleetOps.Controllers.Api;

/// <summary>
/// Architecture endpoint: how the application is put together - layers, request flow,
/// account types and roles, DI services, JSON APIs and the EF Core data model.
/// </summary>
[ApiController]
[Route("api/architecture")]
[Authorize(Roles = FleetRoles.StaffRoles)]
public class ArchitectureApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public ArchitectureApiController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ArchitectureViewModel), StatusCodes.Status200OK)]
    public IActionResult Get()
    {
        var apiControllers = Assembly.GetExecutingAssembly()
            .GetTypes()
            .Where(t => !t.IsAbstract && typeof(ControllerBase).IsAssignableFrom(t))
            .Where(t => t.GetCustomAttribute<ApiControllerAttribute>() != null)
            .ToList();

        var model = new ArchitectureViewModel
        {
            MvcControllerCount = 0,
            ApiControllerCount = apiControllers.Count,
            ApiEndpointCount = apiControllers.Sum(EndpointCount),
            ServiceCount = Services().Count,
            EntityCount = _db.Model.GetEntityTypes()
                .Count(t => t.ClrType.Namespace?.StartsWith("FleetOps", StringComparison.Ordinal) == true),
            Layers = Layers(),
            Flow = Flow(),
            Accounts = Accounts(),
            Services = Services(),
            Apis = apiControllers
                .Select(t => new ApiRow(
                    t.Name,
                    t.GetCustomAttribute<RouteAttribute>()?.Template ?? "(conventional)",
                    EndpointCount(t)))
                .OrderBy(a => a.Route)
                .ToList(),
            Entities = _db.Model.GetEntityTypes()
                .Where(t => t.ClrType.Namespace?.StartsWith("FleetOps", StringComparison.Ordinal) == true)
                .Select(t => new EntityRow(
                    t.ClrType.Name,
                    t.GetTableName() ?? t.ClrType.Name,
                    t.GetProperties().Count(),
                    t.GetForeignKeys().Count()))
                .OrderBy(e => e.Table)
                .ToList()
        };

        return Ok(model);
    }

    private static int EndpointCount(Type controller)
    {
        return controller
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Count(m => m.GetCustomAttributes<HttpMethodAttribute>(inherit: true).Any());
    }

    private static List<LayerRow> Layers() => new()
    {
        new("HTTP layer", "FleetOps/Controllers, FleetOps/Controllers/Api",
            "[ApiController] controllers for JSON endpoints. Protected endpoints carry an [Authorize(Roles = ...)] attribute."),
        new("Contracts", "FleetOps/Dtos/Request, FleetOps/Dtos/Response",
            "Request and response DTOs for the JSON APIs, one class per file."),
        new("Application services", "FleetOps.Business/Services",
            "Fleet (vehicles, drivers, shifts, documents, maintenance, providers, expenses, fuel), Deliveries, Portal (customer and driver portals), Recommendation and Emails. Each one is an interface plus a class."),
        new("Data access", "FleetOps.Data/Data, FleetOps.Data/Data/Configurations, FleetOps.Data/Migrations",
            "ApplicationDbContext (IdentityDbContext<ApplicationUser>), one IEntityTypeConfiguration per entity applied from the assembly, and the EF Core migrations."),
        new("Domain model", "FleetOps.Data/Entities",
            "Entities and enums: vehicles, drivers, customers, deliveries, routes, maintenance, fuel, expenses, payments, shifts, documents and complaints."),
        new("Cross-cutting", "FleetOps/Security, FleetOps/ViewComponents, FleetOps.Business/ViewModels, FleetOps.Business/Helpers",
            "FleetRoles, DashboardRoutes and IdentitySeeder; the shared view components; page view models; status-colour and display helpers.")
    };

    private static List<FlowStep> Flow() => new()
    {
        new(1, "Routing",
            "Attribute-routed JSON APIs live under the /api prefix via MapControllers()."),
        new(2, "Authentication",
            "The ASP.NET Identity cookie identifies the user. Unauthenticated requests receive 401 Unauthorized."),
        new(3, "Password gate",
            "A middleware after authentication returns 403 Forbidden for any signed-in user with MustChangePassword until they update their password via /api/account."),
        new(4, "Authorization",
            "Each controller is restricted by role: Admin, FleetManager, Dispatcher, Driver or Customer. Access denied returns 403 Forbidden."),
        new(5, "Controller",
            "Reads the input, calls a service or the DbContext, then returns JSON."),
        new(6, "Services",
            "Business rules: the delivery workflow, the customer and driver portals, and the vehicle recommendation scoring."),
        new(7, "EF Core",
            "ApplicationDbContext maps the entities through the configurations and runs the queries against SQL Server."),
        new(8, "Response",
            "The controller serialises JSON (with enum string values) for API clients.")
    };

    private static List<AccountRow> Accounts() => new()
    {
        new("Staff", "Admin, FleetManager, Dispatcher", "/api/dashboard",
            "Staff overview. Admin also manages employees via /api/admin/employees; Admin and FleetManager manage vehicles, documents, maintenance and shifts."),
        new("Driver", "Driver", "/api/driver",
            "Own deliveries and shifts, start / deliver / fail a delivery and report a vehicle issue."),
        new("Customer", "Customer", "/api/customer",
            "Own dashboard and deliveries, and delivery requests."),
        new("Seeding", "Roles always, admin from configuration", "/api/account/login",
            "IdentitySeeder creates the five roles and the admin account from AdminAccount in appsettings.Development. The demo driver and customer are seeded in Development only.")
    };

    private static List<ServiceRow> Services() => new()
    {
        new("IVehicleService", "VehicleService", "Vehicles API, VehicleDocuments API"),
        new("IVehicleDocumentService", "VehicleDocumentService", "VehicleDocuments API"),
        new("IDriverService", "DriverService", "Drivers API, Shifts API"),
        new("IDriverShiftService", "DriverShiftService", "Shifts API"),
        new("IMaintenanceService", "MaintenanceService", "Maintenance API"),
        new("IMaintenanceProviderService", "MaintenanceProviderService", "MaintenanceProviders API"),
        new("IExpenseService", "ExpenseService", "Expenses API"),
        new("IFuelService", "FuelService", "FuelRecords API"),
        new("IDeliveryService", "DeliveryService", "CustomerPortalService, Assignments API"),
        new("ICustomerPortalService", "CustomerPortalService", "Customer portal API"),
        new("IDriverPortalService", "DriverPortalService", "Driver portal API"),
        new("IRecommendationService", "RecommendationService", "Dashboard API"),
        new("IEmailService", "SmtpEmailService", "Account API (password reset mail)")
    };
}
