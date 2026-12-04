using FleetOps.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }
    public DbSet<Vehicle> Vehicles { get; set; }

    public DbSet<Driver> Drivers { get; set; }

    public DbSet<VehicleDocument> VehicleDocuments { get; set; }

    public DbSet<DriverShift> DriverShifts { get; set; }
    public DbSet<MaintenanceProvider> MaintenanceProviders { get; set; }

    public DbSet<MaintenanceRecord> MaintenanceRecords { get; set; }

    public DbSet<FuelRecord> FuelRecords { get; set; }

    public DbSet<Expense> Expenses { get; set; }
}

