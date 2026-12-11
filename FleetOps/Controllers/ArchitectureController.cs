using System.Reflection;
using FleetOps.Data;
using FleetOps.Security;
using FleetOps.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Controllers;

/// <summary>
/// Architecture page: how the application is actually put together - layers and folders,
/// the request flow, account types and roles, the services behind DI, the JSON APIs and
/// the EF Core data model. Counts and the entity list are read from the running app, so
/// the page follows the code instead of drifting from it.
/// </summary>
[Authorize(Roles = FleetRoles.StaffRoles)]
public class ArchitectureController : Controller
{
    private readonly ApplicationDbContext _db;

    public ArchitectureController(ApplicationDbContext db)
    {
        _db = db;
    }

    public IActionResult Index()
    {
        var controllers = Assembly.GetExecutingAssembly()
            .GetTypes()
            .Where(t => !t.IsAbstract && typeof(ControllerBase).IsAssignableFrom(t))
            .Where(t => !t.Name.StartsWith("ControllerBase", StringComparison.Ordinal))
            .ToList();

        var mvcControllers = controllers
            .Where(t => typeof(Controller).IsAssignableFrom(t))
            .ToList();

        var apiControllers = controllers
            .Where(t => !typeof(Controller).IsAssignableFrom(t))
            .ToList();

        var model = new ArchitectureViewModel
        {
            MvcControllerCount = mvcControllers.Count,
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

        return View(model);
    }

    private static int EndpointCount(Type controller)
    {
        return controller
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Count(m => m.GetCustomAttributes<HttpMethodAttribute>(inherit: true).Any());
    }

    private static List<LayerRow> Layers() => new()
    {
        new("Presentation", "FleetOps/Views, FleetOps/wwwroot",
            "Razor views for the staff, customer and driver portals. They share _Layout (navigation and shell), _FleetPageStart (flash messages and fleet.css) and the team stylesheets fleetops.css, fleet.css and portal.css."),
        new("HTTP layer", "FleetOps/Controllers, FleetOps/Controllers/Api",
            "MVC controllers for the pages and [ApiController] controllers for JSON. Every controller carries an [Authorize(Roles = ...)] attribute."),
        new("Contracts", "FleetOps.Business/Contracts",
            "Request and response DTOs for the JSON APIs: Assignments, Routes and VehicleDocuments."),
        new("Application services", "FleetOps.Business/Services",
            "Fleet (vehicles, drivers, shifts, documents, maintenance, providers, expenses, fuel), Deliveries, Portal (customer and driver dashboards), Recommendation and Emails. Each one is an interface plus a class."),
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
            "The default route is {controller=Dashboard}/{action=Index}/{id?}. The customer and driver portals use attribute routes (/customer, /driver), and the JSON APIs live under the /api prefix."),
        new(2, "Static assets",
            "MapStaticAssets serves CSS, JavaScript, fonts and images before any controller runs."),
        new(3, "Authentication",
            "The ASP.NET Identity cookie identifies the user. Unauthenticated /api requests get 401, page requests are redirected to /Account/Login."),
        new(4, "Password gate",
            "A middleware after authentication sends any signed-in user with MustChangePassword to /Account/ChangePassword before they reach another page."),
        new(5, "Authorization",
            "Each controller is restricted by role: Admin, FleetManager, Dispatcher, Driver or Customer. Access denied goes to /Account/AccessDenied (403 for APIs)."),
        new(6, "Controller",
            "Reads the input, calls a service or the DbContext, then returns a view for a page or JSON for an API."),
        new(7, "Services",
            "Business rules: the delivery workflow, the customer and driver portals, and the vehicle recommendation scoring."),
        new(8, "EF Core",
            "ApplicationDbContext maps the entities through the configurations and runs the queries against SQL Server."),
        new(9, "Response",
            "Razor renders the view inside _Layout for pages, or the controller serialises JSON for API clients.")
    };

    private static List<AccountRow> Accounts() => new()
    {
        new("Staff", "Admin, FleetManager, Dispatcher", "/Dashboard",
            "Staff overview. Admin also gets the Employees pages; Admin and FleetManager manage vehicles, documents, maintenance and shifts."),
        new("Driver", "Driver", "/DriverPortal",
            "Own deliveries and shifts, start / deliver / fail a delivery and report a vehicle issue."),
        new("Customer", "Customer", "/CustomerPortal",
            "Own dashboard and deliveries, and the delivery request form."),
        new("Seeding", "Roles always, admin from configuration", "/Account/Login",
            "IdentitySeeder creates the five roles and the admin account from AdminAccount in appsettings.Development. The demo driver and customer are seeded in Development only.")
    };

    private static List<ServiceRow> Services() => new()
    {
        new("IVehicleService", "VehicleService", "Vehicles page and API, VehicleDocuments page"),
        new("IVehicleDocumentService", "VehicleDocumentService", "VehicleDocuments page and API"),
        new("IDriverService", "DriverService", "Drivers page and API, Shifts page and API"),
        new("IDriverShiftService", "DriverShiftService", "Shifts page and API"),
        new("IMaintenanceService", "MaintenanceService", "Registered; the Maintenance pages use the DbContext directly"),
        new("IMaintenanceProviderService", "MaintenanceProviderService", "MaintenanceProviders page"),
        new("IExpenseService", "ExpenseService", "Registered; the Expenses pages use the DbContext directly"),
        new("IFuelService", "FuelService", "Registered; the FuelRecords pages use the DbContext directly"),
        new("IDeliveryService", "DeliveryService", "CustomerPortalService, Assignments API"),
        new("ICustomerPortalService", "CustomerPortalService", "Customer portal page and API"),
        new("IDriverPortalService", "DriverPortalService", "Driver portal page and API"),
        new("IRecommendationService", "RecommendationService", "Staff dashboard"),
        new("IEmailService", "SmtpEmailService", "Account (password reset mail)")
    };
}
