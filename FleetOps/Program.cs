using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Security;
using FleetOps.Services;
using FleetOps.Services.Accounts;
using FleetOps.Services.Customers;
using FleetOps.Services.Deliveries;
using FleetOps.Services.Fleet;
using FleetOps.Services.Pricing;
using FleetOps.Services.Recommendation;
using FleetOps.Services.Reports;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;


var builder = WebApplication.CreateBuilder(args);

builder.Services.AddScoped<IDriverShiftService, DriverShiftService>();
builder.Services.AddScoped<IDriverService, DriverService>();
builder.Services.AddScoped<IVehicleService, VehicleService>();
builder.Services.AddScoped<IEmailService, SmtpEmailService>();
builder.Services.AddScoped<IEmployeeService, EmployeeService>();

builder.Services.AddControllers()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()); // "Available" instead of 0
    });
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    var xmlFile = Path.Combine(AppContext.BaseDirectory, "FleetOps.xml");
    if (File.Exists(xmlFile)) options.IncludeXmlComments(xmlFile);

    options.DocInclusionPredicate((_, api) =>
        api.ActionDescriptor.EndpointMetadata
            .OfType<Microsoft.AspNetCore.Mvc.ApiControllerAttribute>().Any());
});

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IVehicleService, VehicleService>();
builder.Services.AddScoped<IVehicleDocumentService, VehicleDocumentService>();
builder.Services.AddScoped<IDriverService, DriverService>();
builder.Services.AddScoped<IDriverShiftService, DriverShiftService>();
builder.Services.AddScoped<IMaintenanceProviderService, MaintenanceProviderService>();
builder.Services.AddScoped<IMaintenanceService, MaintenanceService>();
builder.Services.AddScoped<IExpenseService, ExpenseService>();
builder.Services.AddScoped<IFuelService, FuelService>();

builder.Services.AddScoped<IDeliveryService, DeliveryService>();
builder.Services.AddSingleton(new GovernoratePrices(
    builder.Configuration.GetSection("GovernoratePrices").Get<Dictionary<string, decimal>>()
        ?? new Dictionary<string, decimal>()));
builder.Services.AddScoped<IDeliveryPricing, DeliveryPricing>();
builder.Services.AddScoped<IRecommendationService, RecommendationService>();

builder.Services.Configure<PricingSettings>(
builder.Configuration.GetSection("PricingSettings"));
builder.Services.AddSingleton<IPricingService>(sp =>
    new PricingService(sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<PricingSettings>>().Value));

builder.Services.AddScoped<FleetOps.Services.Deliveries.IDeliveryService, FleetOps.Services.Deliveries.DeliveryService>();
builder.Services.AddScoped<IAssignmentService, AssignmentService>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IComplaintService, ComplaintService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IUserAccountService, UserAccountService>();
builder.Services.AddScoped<FleetOps.Services.Portal.ICustomerPortalService, FleetOps.Services.Portal.CustomerPortalService>();
builder.Services.AddScoped<FleetOps.Services.Portal.IDriverPortalService, FleetOps.Services.Portal.DriverPortalService>();

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Events.OnRedirectToLogin = ctx =>
    {
        ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = ctx =>
    {
        ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
    var db = services.GetRequiredService<ApplicationDbContext>();

    await IdentitySeeder.SeedRolesAsync(roleManager, app.Logger);

    await IdentitySeeder.SeedAdminAsync(
        userManager,
        builder.Configuration,
        app.Logger);

    if (app.Environment.IsDevelopment())
    {
        await IdentitySeeder.SeedAccountTypesAsync(userManager, db, app.Logger);

        // Demo data for the presentation, in Development only: vehicles, drivers, customers,
        // deliveries in every status, payments, fuel, maintenance, expenses and complaints.
        // It only fills what is missing, so starting the app again does not duplicate anything.
        var adminAccount = await userManager.FindByEmailAsync(
            builder.Configuration["AdminAccount:Email"] ?? string.Empty);

        await DemoDataSeeder.SeedAsync(
            db,
            userManager,
            services.GetRequiredService<IDeliveryPricing>(),
            adminAccount?.Id ?? string.Empty,
            app.Logger);
    }

    // Deliveries created before pricing existed have no price, so the customer could never pay
    // and staff could never prepare them. Price them once, on startup, with the same rule as new ones.
    var pricing = services.GetRequiredService<IDeliveryPricing>();
    var unpriced = await db.Deliveries
        .Where(d => d.TotalPrice == null && d.Governorate != null)
        .ToListAsync();

    var priced = 0;

    foreach (var delivery in unpriced)
    {
        var price = pricing.PriceFor(delivery);
        if (price == null) continue;

        delivery.TotalPrice = price;
        priced++;
    }

    if (priced > 0)
    {
        await db.SaveChangesAsync();
        app.Logger.LogInformation(
            "Priced {Count} deliveries from their governorate.", priced);
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler();
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();


app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true)
    {
        var path = context.Request.Path;
        bool allowed =
            path.StartsWithSegments("/api/account", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWithSegments("/swagger", StringComparison.OrdinalIgnoreCase);

        if (!allowed)
        {
            var um = context.RequestServices
                .GetRequiredService<UserManager<ApplicationUser>>();
            var user = await um.GetUserAsync(context.User);

            if (user?.MustChangePassword == true)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }
        }
    }
    await next();
});

app.MapControllers();

app.Run();