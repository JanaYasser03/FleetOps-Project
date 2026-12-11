using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Services.Deliveries;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Route = FleetOps.Models.Route;

namespace FleetOps.Security;

/// <summary>
/// Demo data for the Development database: vehicles, drivers, customers, deliveries in every
/// status, payments, fuel, maintenance, expenses and driver complaints.
///
/// It runs on startup next to IdentitySeeder, only in Development, and only fills what is
/// missing, so starting the app twice does not duplicate a single row.
///
/// How it recognises its own rows on the next run:
///   - vehicles by plate number, drivers by licence number, customers by phone number,
///     maintenance providers by name, login accounts by e-mail;
///   - the demo payments carry a transaction reference that starts with "DEMO-", which is how
///     the seeder knows the demo deliveries (and their items, assignments and history) exist;
///   - fuel, maintenance, expenses and complaints are only seeded into an empty table.
///
/// All dates are worked out from the day the app starts, so the demo never looks out of date.
/// </summary>
public static class DemoDataSeeder
{
    /// <summary>Password of the demo driver logins (same style as the demo accounts in IdentitySeeder).</summary>
    public const string DriverPassword = "Driver123!";

    private const string PaymentReferencePrefix = "DEMO-";

    public static async Task SeedAsync(
        ApplicationDbContext db,
        UserManager<ApplicationUser> users,
        IDeliveryPricing pricing,
        string staffUserId,
        ILogger logger)
    {
        if (string.IsNullOrWhiteSpace(staffUserId))
        {
            logger.LogWarning("Demo data was skipped: there is no staff account to own the demo records.");
            return;
        }

        var today = DateTime.Today;

        var vehicles = await SeedVehiclesAsync(db, today, logger);
        var providers = await SeedMaintenanceProvidersAsync(db, today, logger);
        var drivers = await SeedDriversAsync(db, users, today, logger);
        await SeedShiftsAsync(db, drivers, logger);
        var customers = await SeedCustomersAsync(db, today, logger);

        var deliveries = await SeedDeliveriesAsync(db, pricing, staffUserId, today,
            vehicles, drivers, customers, logger);

        await SeedFuelAsync(db, today, vehicles, drivers, deliveries, logger);
        await SeedMaintenanceAsync(db, providers, vehicles, logger);
        await SeedExpensesAsync(db, staffUserId, today, vehicles, drivers, deliveries, logger);
        await SeedComplaintsAsync(db, today, vehicles, drivers, deliveries, logger);
    }

    // ---------------------------------------------------------------- vehicles

    private static async Task<Dictionary<string, Vehicle>> SeedVehiclesAsync(
        ApplicationDbContext db,
        DateTime today,
        ILogger logger)
    {
        var seeds = new (string Plate, string Make, string Model, short Year, decimal Capacity,
            FuelType Fuel, VehicleStatus Status, decimal Mileage)[]
        {
            ("CAI 2145", "Toyota", "Hiace", 2021, 1200m, FuelType.Diesel, VehicleStatus.Available, 184300m),
            ("CAI 7712", "Isuzu", "NPR", 2019, 3500m, FuelType.Diesel, VehicleStatus.Available, 246800m),
            ("GIZ 3390", "Suzuki", "Carry", 2022, 700m, FuelType.Petrol, VehicleStatus.Available, 62400m),
            ("GIZ 8821", "Hyundai", "H1", 2020, 1000m, FuelType.Diesel, VehicleStatus.Available, 152600m),
            ("ALX 4470", "Chevrolet", "N300", 2018, 650m, FuelType.Petrol, VehicleStatus.UnderMaintenance, 301500m),
            ("CAI 5503", "Mitsubishi", "Canter", 2017, 4000m, FuelType.Diesel, VehicleStatus.OutOfService, 412900m),
            ("GIZ 1298", "Toyota", "Land Cruiser Pickup", 2023, 900m, FuelType.Diesel, VehicleStatus.Available, 41200m),
            ("ALX 6642", "Fiat", "Ducato", 2020, 1500m, FuelType.Diesel, VehicleStatus.Available, 208700m)
        };

        var vehicles = new Dictionary<string, Vehicle>(StringComparer.OrdinalIgnoreCase);

        foreach (var seed in seeds)
        {
            var vehicle = await db.Vehicles.FirstOrDefaultAsync(v => v.PlateNumber == seed.Plate);

            if (vehicle == null)
            {
                vehicle = new Vehicle
                {
                    PlateNumber = seed.Plate,
                    Make = seed.Make,
                    Model = seed.Model,
                    Year = seed.Year,
                    Capacity = seed.Capacity,
                    FuelType = seed.Fuel,
                    CurrentMileage = seed.Mileage,
                    Status = seed.Status,
                    CreatedAt = DateTime.UtcNow
                };

                db.Vehicles.Add(vehicle);
                await db.SaveChangesAsync();
            }

            vehicles[seed.Plate] = vehicle;
        }

        // Registration and insurance are the two documents the app checks before it lets a
        // vehicle be assigned. ALX 6642 keeps a registration that expires in 12 days so the
        // "expiring soon" warning has something to show, and CAI 5503 keeps an expired
        // insurance as history for a vehicle that is out of service anyway.
        foreach (var vehicle in vehicles.Values)
        {
            var registrationExpiry = vehicle.PlateNumber == "ALX 6642"
                ? today.AddDays(12)
                : today.AddMonths(8);

            await EnsureDocumentAsync(db, vehicle.VehicleId, DocumentType.Registration,
                "REG-" + vehicle.PlateNumber.Replace(" ", ""),
                today.AddYears(-2), registrationExpiry);

            var insuranceExpiry = vehicle.PlateNumber == "CAI 5503"
                ? today.AddMonths(-2)
                : today.AddMonths(6);

            await EnsureDocumentAsync(db, vehicle.VehicleId, DocumentType.Insurance,
                "INS-" + vehicle.PlateNumber.Replace(" ", ""),
                today.AddMonths(-10), insuranceExpiry);
        }

        foreach (var plate in new[] { "CAI 2145", "GIZ 3390", "GIZ 1298" })
        {
            await EnsureDocumentAsync(db, vehicles[plate].VehicleId, DocumentType.TechnicalInspection,
                "TIN-" + plate.Replace(" ", ""),
                today.AddMonths(-9), today.AddMonths(3));
        }

        logger.LogInformation("Demo data: {Count} vehicles are ready.", vehicles.Count);
        return vehicles;
    }

    private static async Task EnsureDocumentAsync(
        ApplicationDbContext db,
        int vehicleId,
        DocumentType type,
        string number,
        DateTime issueDate,
        DateTime expiryDate)
    {
        if (await db.VehicleDocuments.AnyAsync(d => d.VehicleId == vehicleId && d.DocumentType == type))
        {
            return;
        }

        db.VehicleDocuments.Add(new VehicleDocument
        {
            VehicleId = vehicleId,
            DocumentType = type,
            DocumentNumber = number,
            IssueDate = DateOnly.FromDateTime(issueDate),
            ExpiryDate = DateOnly.FromDateTime(expiryDate)
        });

        await db.SaveChangesAsync();
    }

    // ------------------------------------------------------ maintenance providers

    private static async Task<Dictionary<string, MaintenanceProvider>> SeedMaintenanceProvidersAsync(
        ApplicationDbContext db,
        DateTime today,
        ILogger logger)
    {
        var seeds = new (string Name, string Contact, string Phone, string Email, string Address)[]
        {
            ("Auto Service Egypt - Nasr City", "Hany Rashad", "0222671234",
                "service@autoservice-eg.com", "18 Abbas El-Akkad St., Nasr City, Cairo"),
            ("El-Mohandes Workshop", "Sabry El-Mohandes", "0233456789",
                "workshop@elmohandes-eg.com", "7 Gameat El-Dowal St., Mohandessin, Giza"),
            ("Canter Care Center", "Wael Fathy", "0238376543",
                "info@cantercare-eg.com", "Industrial Zone, 6th of October, Giza")
        };

        var providers = new Dictionary<string, MaintenanceProvider>(StringComparer.OrdinalIgnoreCase);

        foreach (var seed in seeds)
        {
            var provider = await db.MaintenanceProviders.FirstOrDefaultAsync(p => p.Name == seed.Name);

            if (provider == null)
            {
                provider = new MaintenanceProvider
                {
                    Name = seed.Name,
                    ContactPerson = seed.Contact,
                    PhoneNumber = seed.Phone,
                    Email = seed.Email,
                    Address = seed.Address,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                db.MaintenanceProviders.Add(provider);
                await db.SaveChangesAsync();
            }

            providers[seed.Name] = provider;
        }

        logger.LogInformation("Demo data: {Count} maintenance providers are ready.", providers.Count);
        return providers;
    }

    // ---------------------------------------------------------------- drivers

    private static async Task<Dictionary<string, Driver>> SeedDriversAsync(
        ApplicationDbContext db,
        UserManager<ApplicationUser> users,
        DateTime today,
        ILogger logger)
    {
        // ExpiryDays is counted from today: Karim's licence runs out in 20 days, Mahmoud's
        // expired a month ago, and Youssef is on leave. Those three show the rules that stop a
        // driver from being assigned.
        var seeds = new (string FullName, string Email, string Phone, string Licence,
            int ExpiryDays, EmploymentStatus Status)[]
        {
            ("Mohamed Adel", "mohamed.adel@fleetops.local", "01011223344", "CAI-2019-4471", 730, EmploymentStatus.Active),
            ("Ahmed Samir", "ahmed.samir@fleetops.local", "01122334455", "GIZ-2020-8823", 400, EmploymentStatus.Active),
            ("Karim Fouad", "karim.fouad@fleetops.local", "01233445566", "ALX-2018-1190", 20, EmploymentStatus.Active),
            ("Mahmoud Ibrahim", "mahmoud.ibrahim@fleetops.local", "01044556677", "CAI-2017-6604", -30, EmploymentStatus.Active),
            ("Youssef Nabil", "youssef.nabil@fleetops.local", "01155667788", "GIZ-2021-3356", 1095, EmploymentStatus.OnLeave)
        };

        var drivers = new Dictionary<string, Driver>(StringComparer.OrdinalIgnoreCase);

        foreach (var seed in seeds)
        {
            var driver = await db.Drivers.FirstOrDefaultAsync(d => d.LicenseNumber == seed.Licence);

            if (driver == null)
            {
                var user = await EnsureUserAsync(users, logger, seed.Email, seed.FullName,
                    seed.Phone, AccountType.Driver, FleetRoles.Driver, DriverPassword);

                if (user == null)
                {
                    continue;
                }

                if (await db.Drivers.AnyAsync(d => d.ApplicationUserId == user.Id))
                {
                    logger.LogWarning(
                        "Demo data: {Email} is already linked to another driver, so {Licence} was skipped.",
                        seed.Email, seed.Licence);
                    continue;
                }

                driver = new Driver
                {
                    ApplicationUserId = user.Id,
                    FullName = seed.FullName,
                    PhoneNumber = seed.Phone,
                    Email = seed.Email,
                    LicenseNumber = seed.Licence,
                    LicenseExpiryDate = DateOnly.FromDateTime(today.AddDays(seed.ExpiryDays)),
                    EmploymentStatus = seed.Status,
                    CreatedAt = DateTime.UtcNow
                };

                db.Drivers.Add(driver);
                await db.SaveChangesAsync();
            }

            drivers[seed.Licence] = driver;
        }

        logger.LogInformation("Demo data: {Count} drivers are ready.", drivers.Count);
        return drivers;
    }

    /// <summary>
    /// Finds the login account by e-mail, creates it when it does not exist, and makes sure it
    /// holds the role. Returns null when the account cannot be created (the caller then skips
    /// the row instead of saving a driver without an account).
    /// </summary>
    private static async Task<ApplicationUser?> EnsureUserAsync(
        UserManager<ApplicationUser> users,
        ILogger logger,
        string email,
        string fullName,
        string? phone,
        AccountType type,
        string role,
        string password)
    {
        var user = await users.FindByEmailAsync(email);

        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                PhoneNumber = phone,
                EmailConfirmed = true,
                IsActive = true,
                // Demo logins must work straight away, so they are not forced to change it.
                MustChangePassword = false,
                AccountType = type
            };

            var created = await users.CreateAsync(user, password);

            if (!created.Succeeded)
            {
                logger.LogError("Demo data: could not create {Email}: {Errors}", email,
                    string.Join(", ", created.Errors.Select(e => e.Description)));
                return null;
            }
        }

        if (!await users.IsInRoleAsync(user, role))
        {
            var inRole = await users.AddToRoleAsync(user, role);

            if (!inRole.Succeeded)
            {
                logger.LogError("Demo data: could not add {Email} to {Role}: {Errors}", email, role,
                    string.Join(", ", inRole.Errors.Select(e => e.Description)));
            }
        }

        return user;
    }

    private static async Task SeedShiftsAsync(
        ApplicationDbContext db,
        Dictionary<string, Driver> drivers,
        ILogger logger)
    {
        var now = DateTime.Now;
        var added = 0;

        foreach (var driver in drivers.Values)
        {
            if (await db.DriverShifts.AnyAsync(s => s.DriverId == driver.DriverId))
            {
                continue;
            }

            // One shift a day, 07:00 to 19:00, for the five days behind and the five ahead,
            // so any delivery the seeder plans has a shift that covers it.
            for (var day = -5; day <= 5; day++)
            {
                var start = now.Date.AddDays(day).AddHours(7);
                var end = start.AddHours(12);

                db.DriverShifts.Add(new DriverShift
                {
                    DriverId = driver.DriverId,
                    StartTime = start,
                    EndTime = end,
                    Status = end <= now
                        ? ShiftStatus.Completed
                        : start <= now
                            ? ShiftStatus.InProgress
                            : ShiftStatus.Scheduled
                });

                added++;
            }
        }

        if (added > 0)
        {
            await db.SaveChangesAsync();
        }

        logger.LogInformation("Demo data: {Count} driver shifts are ready.", added);
    }

    // ---------------------------------------------------------------- customers

    private static async Task<Dictionary<string, Customer>> SeedCustomersAsync(
        ApplicationDbContext db,
        DateTime today,
        ILogger logger)
    {
        var seeds = new (string FullName, string Phone, string Email, string Address)[]
        {
            ("Nour El-Sayed", "01001234567", "nour.elsayed@example.com",
                "12 Makram Ebeid St., Nasr City, Cairo"),
            ("Hoda Fathy", "01112345678", "hoda.fathy@example.com",
                "5 El-Tahrir St., Dokki, Giza"),
            ("Tarek Mostafa", "01223456789", "tarek.mostafa@example.com",
                "22 Sidi Gaber St., Sidi Gaber, Alexandria"),
            ("Salma Adel", "01534567890", "salma.adel@example.com",
                "9 Road 9, Maadi, Cairo"),
            ("Mostafa Kamal", "01098765432", "mostafa.kamal@example.com",
                "Block 12, 6th of October, Giza")
        };

        var customers = new Dictionary<string, Customer>(StringComparer.OrdinalIgnoreCase);

        foreach (var seed in seeds)
        {
            var customer = await db.Customers.FirstOrDefaultAsync(c => c.PhoneNumber == seed.Phone);

            if (customer == null)
            {
                customer = new Customer
                {
                    FullName = seed.FullName,
                    PhoneNumber = seed.Phone,
                    Email = seed.Email,
                    Address = seed.Address,
                    CreatedAt = today.AddMonths(-2)
                };

                db.Customers.Add(customer);
                await db.SaveChangesAsync();
            }

            customers[seed.FullName] = customer;
        }

        // The customer login from IdentitySeeder already has a customer record. Deliveries are
        // added to it too, so signing in as that customer shows a real dashboard.
        var demoLogin = await db.Customers.FirstOrDefaultAsync(c => c.Email == "customer@fleetops.local");

        if (demoLogin != null)
        {
            customers["Demo Customer"] = demoLogin;
        }

        logger.LogInformation("Demo data: {Count} customers are ready.", customers.Count);
        return customers;
    }

    // ---------------------------------------------------------------- deliveries

    private static async Task<Dictionary<string, Delivery>> SeedDeliveriesAsync(
        ApplicationDbContext db,
        IDeliveryPricing pricing,
        string staffUserId,
        DateTime today,
        Dictionary<string, Vehicle> vehicles,
        Dictionary<string, Driver> drivers,
        Dictionary<string, Customer> customers,
        ILogger logger)
    {
        // The demo payments are the marker: when one of them is already there, the deliveries,
        // their items, assignments, history and routes were seeded on an earlier run.
        if (await db.Payments.AnyAsync(p =>
                p.TransactionReference != null &&
                p.TransactionReference.StartsWith(PaymentReferencePrefix)))
        {
            logger.LogInformation("Demo data: the demo deliveries are already in the database.");
            return new Dictionary<string, Delivery>();
        }

        var number = 0;
        string NextReference() => PaymentReferencePrefix + (++number).ToString("0000");

        // The cost rows below (fuel, maintenance, expenses, complaints) point at these deliveries.
        var created = new Dictionary<string, Delivery>();

        var nour = customers["Nour El-Sayed"];
        var hoda = customers["Hoda Fathy"];
        var tarek = customers["Tarek Mostafa"];
        var salma = customers["Salma Adel"];
        var mostafa = customers["Mostafa Kamal"];

        // ---- Delivered deliveries (they fill the history, the reports and the driver pages) ----

        var delivered1 = await CreateDeliveryAsync(db, pricing, staffUserId, nour,
            "12 Makram Ebeid St., Nasr City, Cairo",
            "44 El-Hegaz St., Heliopolis, Cairo",
            "Cairo", today.AddDays(-6).AddHours(9), DeliveryPriority.Normal,
            new[] { ("Office chairs", 6, 12m), ("Office desks", 2, 25m) },
            PaymentMethod.Cash, PaymentStatus.Paid, NextReference(),
            today.AddDays(-7).AddHours(10), logger);

        var assignment1 = await AssignToAsync(db, delivered1, vehicles["CAI 2145"],
            drivers["CAI-2019-4471"], staffUserId, delivered1.ScheduledDate.AddHours(-1));

        await MoveToAsync(db, delivered1, assignment1, DeliveryStatus.InTransit,
            delivered1.ScheduledDate.AddMinutes(15), staffUserId, null);

        await MoveToAsync(db, delivered1, assignment1, DeliveryStatus.Delivered,
            delivered1.ScheduledDate.AddHours(3), staffUserId, "Handed to the customer at the store.");

        await AddRouteAsync(db, delivered1,
            "FleetOps warehouse, Nasr City", "44 El-Hegaz St., Heliopolis, Cairo",
            14.5m, 1.5, RouteStatus.Completed, delivered1.ScheduledDate.AddHours(-1),
            new[]
            {
                (1, "FleetOps warehouse, Nasr City, Cairo", StopType.Pickup),
                (2, "44 El-Hegaz St., Heliopolis, Cairo", StopType.Dropoff)
            });

        var delivered2 = await CreateDeliveryAsync(db, pricing, staffUserId, hoda,
            "5 El-Tahrir St., Dokki, Giza",
            "18 El-Haram St., Faisal, Giza",
            "Giza", today.AddDays(-5).AddHours(10), DeliveryPriority.High,
            new[] { ("Refrigerators", 1, 85m) },
            PaymentMethod.BankTransfer, PaymentStatus.Paid, NextReference(),
            today.AddDays(-6).AddHours(12), logger);

        var assignment2 = await AssignToAsync(db, delivered2, vehicles["GIZ 3390"],
            drivers["GIZ-2020-8823"], staffUserId, delivered2.ScheduledDate.AddHours(-2));

        await MoveToAsync(db, delivered2, assignment2, DeliveryStatus.InTransit,
            delivered2.ScheduledDate.AddMinutes(5), staffUserId, null);

        await MoveToAsync(db, delivered2, assignment2, DeliveryStatus.Delivered,
            delivered2.ScheduledDate.AddHours(2), staffUserId, null);

        var delivered3 = await CreateDeliveryAsync(db, pricing, staffUserId, tarek,
            "22 Sidi Gaber St., Sidi Gaber, Alexandria",
            "3 El-Geish Rd., Sidi Gaber, Alexandria",
            "Alexandria", today.AddDays(-4).AddHours(8.5), DeliveryPriority.Normal,
            new[] { ("Pharmacy cartons", 10, 8m) },
            PaymentMethod.Card, PaymentStatus.Paid, NextReference(),
            today.AddDays(-5).AddHours(9), logger);

        var assignment3 = await AssignToAsync(db, delivered3, vehicles["ALX 6642"],
            drivers["ALX-2018-1190"], staffUserId, delivered3.ScheduledDate.AddHours(-1));

        await MoveToAsync(db, delivered3, assignment3, DeliveryStatus.InTransit,
            delivered3.ScheduledDate.AddMinutes(20), staffUserId, null);

        await MoveToAsync(db, delivered3, assignment3, DeliveryStatus.Delivered,
            delivered3.ScheduledDate.AddHours(2), staffUserId, null);

        await AddRouteAsync(db, delivered3,
            "FleetOps depot, Sidi Gaber, Alexandria", "3 El-Geish Rd., Sidi Gaber, Alexandria",
            9.2m, 1.0, RouteStatus.Completed, delivered3.ScheduledDate.AddHours(-1),
            new[]
            {
                (1, "FleetOps depot, Sidi Gaber, Alexandria", StopType.Pickup),
                (2, "3 El-Geish Rd., Sidi Gaber, Alexandria", StopType.Dropoff)
            });

        var delivered4 = await CreateDeliveryAsync(db, pricing, staffUserId, salma,
            "9 Road 9, Maadi, Cairo",
            "70 El-Merghany St., Heliopolis, Cairo",
            "Cairo", today.AddDays(-3).AddHours(14), DeliveryPriority.Urgent,
            new[] { ("Laptop boxes", 4, 5m) },
            PaymentMethod.Cash, PaymentStatus.Paid, NextReference(),
            today.AddDays(-4).AddHours(16), logger);

        var assignment4 = await AssignToAsync(db, delivered4, vehicles["GIZ 1298"],
            drivers["CAI-2019-4471"], staffUserId, delivered4.ScheduledDate.AddHours(-3));

        await MoveToAsync(db, delivered4, assignment4, DeliveryStatus.InTransit,
            delivered4.ScheduledDate.AddMinutes(10), staffUserId, null);

        await MoveToAsync(db, delivered4, assignment4, DeliveryStatus.Delivered,
            delivered4.ScheduledDate.AddMinutes(95), staffUserId, "Urgent order, delivered early.");

        // ---- Failed and cancelled: the two statuses that need a written reason ----

        var failed = await CreateDeliveryAsync(db, pricing, staffUserId, mostafa,
            "Block 12, 6th of October, Giza",
            "12 El-Gomhoria St., Fayoum",
            "Fayoum", today.AddDays(-2).AddHours(11), DeliveryPriority.Normal,
            new[] { ("Building materials", 20, 25m) },
            PaymentMethod.Cash, PaymentStatus.Paid, NextReference(),
            today.AddDays(-3).AddHours(9), logger);

        var failedAssignment = await AssignToAsync(db, failed, vehicles["CAI 7712"],
            drivers["GIZ-2020-8823"], staffUserId, failed.ScheduledDate.AddHours(-1));

        await MoveToAsync(db, failed, failedAssignment, DeliveryStatus.InTransit,
            failed.ScheduledDate.AddMinutes(5), staffUserId, null);

        await MoveToAsync(db, failed, failedAssignment, DeliveryStatus.Failed,
            failed.ScheduledDate.AddHours(2), staffUserId,
            "Customer refused the load at the door: the bags were torn and wet.");

        var cancelled = await CreateDeliveryAsync(db, pricing, staffUserId, hoda,
            "5 El-Tahrir St., Dokki, Giza",
            "9 El-Nasr St., Mansheya, Alexandria",
            "Alexandria", today.AddDays(-1).AddHours(9), DeliveryPriority.Normal,
            new[] { ("Furniture boxes", 8, 10m) },
            PaymentMethod.Card, PaymentStatus.Refunded, NextReference(),
            today.AddDays(-2).AddHours(11), logger);

        await MoveToAsync(db, cancelled, null, DeliveryStatus.Cancelled,
            today.AddDays(-2).AddHours(15), staffUserId,
            "Customer cancelled: the shipment was postponed to next week.");

        // ---- On the road right now, and prepared for tomorrow ----

        var onTheRoad = await CreateDeliveryAsync(db, pricing, staffUserId, nour,
            "12 Makram Ebeid St., Nasr City, Cairo",
            "30 El-Batal Ahmed Abdel Aziz St., Mohandessin, Giza",
            "Giza", today.AddHours(9), DeliveryPriority.High,
            new[] { ("Supermarket stock", 25, 12m), ("Cleaning supplies", 10, 6m) },
            PaymentMethod.Card, PaymentStatus.Paid, NextReference(),
            today.AddDays(-1).AddHours(13), logger);

        var roadAssignment = await AssignToAsync(db, onTheRoad, vehicles["CAI 2145"],
            drivers["CAI-2019-4471"], staffUserId, today.AddHours(8));

        await MoveToAsync(db, onTheRoad, roadAssignment, DeliveryStatus.InTransit,
            today.AddHours(9).AddMinutes(20), staffUserId, null);

        await AddRouteAsync(db, onTheRoad,
            "FleetOps warehouse, Nasr City", "30 El-Batal Ahmed Abdel Aziz St., Mohandessin, Giza",
            21.4m, 2.0, RouteStatus.InProgress, today.AddHours(8),
            new[]
            {
                (1, "FleetOps warehouse, Nasr City, Cairo", StopType.Pickup),
                (2, "30 El-Batal Ahmed Abdel Aziz St., Mohandessin, Giza", StopType.Dropoff)
            });

        var assigned1 = await CreateDeliveryAsync(db, pricing, staffUserId, salma,
            "9 Road 9, Maadi, Cairo",
            "5 El-Thawra St., Heliopolis, Cairo",
            "Cairo", today.AddDays(1).AddHours(8), DeliveryPriority.Normal,
            new[] { ("Medical supplies", 12, 9m) },
            PaymentMethod.BankTransfer, PaymentStatus.Paid, NextReference(),
            today.AddDays(-1).AddHours(9), logger);

        await AssignToAsync(db, assigned1, vehicles["GIZ 8821"],
            drivers["GIZ-2020-8823"], staffUserId, today.AddHours(17));

        await AddRouteAsync(db, assigned1,
            "FleetOps warehouse, Nasr City", "5 El-Thawra St., Heliopolis, Cairo",
            16.8m, 1.5, RouteStatus.Planned, today.AddHours(17),
            new[]
            {
                (1, "FleetOps warehouse, Nasr City, Cairo", StopType.Pickup),
                (2, "5 El-Thawra St., Heliopolis, Cairo", StopType.Dropoff)
            });

        var assigned2 = await CreateDeliveryAsync(db, pricing, staffUserId, tarek,
            "22 Sidi Gaber St., Sidi Gaber, Alexandria",
            "60 El-Horreya Rd., Sidi Gaber, Alexandria",
            "Alexandria", today.AddDays(1).AddHours(9), DeliveryPriority.High,
            new[] { ("Spare parts", 15, 18m) },
            PaymentMethod.Cash, PaymentStatus.Paid, NextReference(),
            today.AddDays(-1).AddHours(10), logger);

        await AssignToAsync(db, assigned2, vehicles["GIZ 3390"],
            drivers["ALX-2018-1190"], staffUserId, today.AddHours(17).AddMinutes(30));

        // ---- Pending and paid: ready to be assigned in front of the examiner ----

        var readyToAssign = await CreateDeliveryAsync(db, pricing, staffUserId, mostafa,
            "Block 12, 6th of October, Giza",
            "7 El-Madina St., Fayoum",
            "Fayoum", today.AddDays(1).AddHours(10), DeliveryPriority.Normal,
            new[] { ("Cement bags", 40, 20m), ("Steel bars", 10, 20m) },
            PaymentMethod.Cash, PaymentStatus.Paid, NextReference(),
            today.AddDays(-1).AddHours(11), logger);

        // These two overlap in time on purpose: open the Assign page of both, assign the first,
        // then submit the second with the same driver and vehicle, and the overlap check refuses it.
        var conflictA = await CreateDeliveryAsync(db, pricing, staffUserId, nour,
            "12 Makram Ebeid St., Nasr City, Cairo",
            "8 Mostafa El-Nahas St., Nasr City, Cairo",
            "Cairo", today.AddDays(1).AddHours(14), DeliveryPriority.High,
            new[] { ("Printing paper", 30, 5m) },
            PaymentMethod.Card, PaymentStatus.Paid, NextReference(),
            today.AddDays(-1).AddHours(12), logger);

        var conflictB = await CreateDeliveryAsync(db, pricing, staffUserId, hoda,
            "5 El-Tahrir St., Dokki, Giza",
            "11 El-Batal Ahmed Abdel Aziz St., Mohandessin, Giza",
            "Giza", today.AddDays(1).AddHours(15), DeliveryPriority.Normal,
            new[] { ("Water bottles", 60, 4m) },
            PaymentMethod.Cash, PaymentStatus.Paid, NextReference(),
            today.AddDays(-1).AddHours(12.5), logger);

        // ---- Not paid: assignment is blocked until the customer pays ----

        await CreateDeliveryAsync(db, pricing, staffUserId, salma,
            "9 Road 9, Maadi, Cairo",
            "20 El-Nasr St., Nasr City, Cairo",
            "Cairo", today.AddDays(3).AddHours(10), DeliveryPriority.Normal,
            new[] { ("Clothes bales", 10, 15m) },
            PaymentMethod.Card, PaymentStatus.Failed, NextReference(),
            today.AddHours(-2), logger);

        await CreateDeliveryAsync(db, pricing, staffUserId, mostafa,
            "Block 12, 6th of October, Giza",
            "3 El-Merghany St., Heliopolis, Cairo",
            "Giza", today.AddDays(2).AddHours(11), DeliveryPriority.Low,
            new[] { ("Office files", 5, 6m) },
            PaymentMethod.BankTransfer, PaymentStatus.Pending, NextReference(),
            today.AddHours(-1), logger);

        // ---- The customer login from IdentitySeeder gets a current order and a finished one ----

        if (customers.TryGetValue("Demo Customer", out var demoCustomer))
        {
            await CreateDeliveryAsync(db, pricing, staffUserId, demoCustomer,
                "18 Makram Ebeid St., Nasr City, Cairo",
                "6 El-Sayad St., Mohandessin, Giza",
                "Giza", today.AddDays(4).AddHours(10), DeliveryPriority.Normal,
                new[] { ("Home appliances", 3, 20m) },
                PaymentMethod.Card, PaymentStatus.Paid, NextReference(),
                today.AddHours(-3), logger);

            var demoDone = await CreateDeliveryAsync(db, pricing, staffUserId, demoCustomer,
                "18 Makram Ebeid St., Nasr City, Cairo",
                "12 El-Merghany St., Heliopolis, Cairo",
                "Cairo", today.AddDays(-7).AddHours(10), DeliveryPriority.Normal,
                new[] { ("Bedroom set", 2, 45m) },
                PaymentMethod.Cash, PaymentStatus.Paid, NextReference(),
                today.AddDays(-8).AddHours(10), logger);

            var demoAssignment = await AssignToAsync(db, demoDone, vehicles["GIZ 1298"],
                drivers["GIZ-2020-8823"], staffUserId, demoDone.ScheduledDate.AddHours(-1));

            await MoveToAsync(db, demoDone, demoAssignment, DeliveryStatus.InTransit,
                demoDone.ScheduledDate.AddMinutes(10), staffUserId, null);

            await MoveToAsync(db, demoDone, demoAssignment, DeliveryStatus.Delivered,
                demoDone.ScheduledDate.AddHours(2), staffUserId, null);

            created["demoDelivered"] = demoDone;
        }

        created["delivered1"] = delivered1;
        created["delivered2"] = delivered2;
        created["delivered3"] = delivered3;
        created["delivered4"] = delivered4;
        created["failed"] = failed;
        created["cancelled"] = cancelled;
        created["onTheRoad"] = onTheRoad;
        created["assigned1"] = assigned1;
        created["assigned2"] = assigned2;
        created["readyToAssign"] = readyToAssign;
        created["conflictA"] = conflictA;
        created["conflictB"] = conflictB;

        logger.LogInformation("Demo data: {Count} deliveries are ready.", created.Count);
        return created;
    }

    /// <summary>Creates one delivery with its items, its first history row and its payment.</summary>
    private static async Task<Delivery> CreateDeliveryAsync(
        ApplicationDbContext db,
        IDeliveryPricing pricing,
        string staffUserId,
        Customer customer,
        string pickupAddress,
        string deliveryAddress,
        string governorate,
        DateTime scheduledDate,
        DeliveryPriority priority,
        (string Name, int Quantity, decimal UnitWeight)[] items,
        PaymentMethod method,
        PaymentStatus paymentStatus,
        string reference,
        DateTime createdAt,
        ILogger logger)
    {
        var price = pricing.PriceFor(governorate);

        if (price == null)
        {
            logger.LogWarning(
                "Demo data: the governorate {Governorate} has no price in appsettings, so the delivery was priced at 0.",
                governorate);
        }

        var delivery = new Delivery
        {
            CustomerId = customer.CustomerId,
            CreatedByUserId = staffUserId,
            PickupAddress = pickupAddress,
            DeliveryAddress = deliveryAddress,
            Governorate = governorate,
            ScheduledDate = scheduledDate,
            DurationHours = DeliveryService.DefaultDurationHours,
            RequiredCapacity = items.Sum(i => i.Quantity * i.UnitWeight),
            Priority = priority,
            Status = DeliveryStatus.Pending,
            TotalPrice = price ?? 0m,
            CreatedAt = createdAt
        };

        foreach (var item in items)
        {
            delivery.Items.Add(new DeliveryItem
            {
                ItemName = item.Name,
                Quantity = item.Quantity,
                UnitWeight = item.UnitWeight
            });
        }

        delivery.StatusHistory.Add(new DeliveryStatusHistory
        {
            PreviousStatus = null,
            NewStatus = DeliveryStatus.Pending,
            ChangedAt = createdAt,
            ChangedByUserId = staffUserId,
            Notes = "Delivery created"
        });

        delivery.Payments.Add(new Payment
        {
            Amount = price ?? 0m,
            Method = method,
            Status = paymentStatus,
            PaymentDate = createdAt.AddMinutes(30),
            TransactionReference = reference,
            RecordedByUserId = staffUserId
        });

        db.Deliveries.Add(delivery);
        await db.SaveChangesAsync();
        return delivery;
    }

    /// <summary>Assigns a vehicle and a driver, and moves the delivery to Assigned.</summary>
    private static async Task<DeliveryAssignment> AssignToAsync(
        ApplicationDbContext db,
        Delivery delivery,
        Vehicle vehicle,
        Driver driver,
        string staffUserId,
        DateTime assignedAt)
    {
        var assignment = new DeliveryAssignment
        {
            DeliveryId = delivery.DeliveryId,
            VehicleId = vehicle.VehicleId,
            DriverId = driver.DriverId,
            AssignedByUserId = staffUserId,
            AssignedAt = assignedAt,
            Status = AssignmentStatus.Assigned
        };

        db.DeliveryAssignments.Add(assignment);

        db.DeliveryStatusHistories.Add(new DeliveryStatusHistory
        {
            DeliveryId = delivery.DeliveryId,
            PreviousStatus = delivery.Status,
            NewStatus = DeliveryStatus.Assigned,
            ChangedAt = assignedAt,
            ChangedByUserId = staffUserId,
            Notes = $"Vehicle {vehicle.PlateNumber}, driver {driver.FullName}"
        });

        delivery.Status = DeliveryStatus.Assigned;
        await db.SaveChangesAsync();

        return assignment;
    }

    /// <summary>
    /// Moves a delivery to a new status, keeping the assignment in step with it, the same way
    /// DeliveryService.ChangeStatusAsync does when staff click the status button.
    /// </summary>
    private static async Task MoveToAsync(
        ApplicationDbContext db,
        Delivery delivery,
        DeliveryAssignment? assignment,
        DeliveryStatus newStatus,
        DateTime when,
        string staffUserId,
        string? notes)
    {
        if (assignment != null)
        {
            switch (newStatus)
            {
                case DeliveryStatus.InTransit:
                    assignment.Status = AssignmentStatus.InProgress;
                    assignment.StartedAt = when;
                    break;

                case DeliveryStatus.Delivered:
                    assignment.Status = AssignmentStatus.Completed;
                    assignment.CompletedAt = when;
                    break;

                case DeliveryStatus.Cancelled:
                case DeliveryStatus.Failed:
                    assignment.Status = AssignmentStatus.Cancelled;
                    break;
            }
        }

        db.DeliveryStatusHistories.Add(new DeliveryStatusHistory
        {
            DeliveryId = delivery.DeliveryId,
            PreviousStatus = delivery.Status,
            NewStatus = newStatus,
            ChangedAt = when,
            ChangedByUserId = staffUserId,
            Notes = notes
        });

        delivery.Status = newStatus;

        if (newStatus == DeliveryStatus.Delivered)
        {
            delivery.DeliveredAt = when;
        }

        await db.SaveChangesAsync();
    }

    private static async Task AddRouteAsync(
        ApplicationDbContext db,
        Delivery delivery,
        string startLocation,
        string endLocation,
        decimal distanceKm,
        double hours,
        RouteStatus status,
        DateTime createdAt,
        (int Order, string Location, StopType Type)[] stops)
    {
        if (await db.Routes.AnyAsync(r => r.DeliveryId == delivery.DeliveryId))
        {
            return;
        }

        var route = new Route
        {
            DeliveryId = delivery.DeliveryId,
            StartLocation = startLocation,
            EndLocation = endLocation,
            EstimatedDistance = distanceKm,
            EstimatedDuration = TimeSpan.FromHours(hours),
            RouteStatus = status,
            CreatedAt = createdAt
        };

        foreach (var stop in stops)
        {
            route.Stops.Add(new RouteStop
            {
                StopOrder = stop.Order,
                Location = stop.Location,
                StopType = stop.Type,
                EstimatedArrival = createdAt.AddMinutes(30 * stop.Order)
            });
        }

        db.Routes.Add(route);
        await db.SaveChangesAsync();
    }

    // ---------------------------------------------------------------- fuel records

    private static async Task SeedFuelAsync(
        ApplicationDbContext db,
        DateTime today,
        Dictionary<string, Vehicle> vehicles,
        Dictionary<string, Driver> drivers,
        Dictionary<string, Delivery> deliveries,
        ILogger logger)
    {
        if (await db.FuelRecords.AnyAsync())
        {
            logger.LogInformation("Demo data: fuel records already exist, so none were added.");
            return;
        }

        var seeds = new (string Plate, string Licence, string Delivery, int DayOffset,
            decimal Quantity, decimal Cost, string Station, int Mileage)[]
        {
            ("CAI 2145", "CAI-2019-4471", "delivered1", -6, 45m, 618.75m, "TotalEnergies - Nasr City", 184100),
            ("GIZ 3390", "GIZ-2020-8823", "delivered2", -5, 30m, 472.50m, "ChillOut - Maadi", 62100),
            ("ALX 6642", "ALX-2018-1190", "delivered3", -4, 55m, 756.25m, "TAQA - Sidi Gaber", 208400),
            ("GIZ 1298", "CAI-2019-4471", "delivered4", -3, 40m, 550.00m, "Mobil - 6th of October", 40900),
            ("CAI 7712", "GIZ-2020-8823", "failed", -2, 90m, 1237.50m, "Wataniya - Mohandessin", 246500),
            ("CAI 2145", "CAI-2019-4471", "onTheRoad", 0, 50m, 687.50m, "TotalEnergies - Nasr City", 184300)
        };

        foreach (var seed in seeds)
        {
            if (!vehicles.TryGetValue(seed.Plate, out var vehicle)) continue;
            if (!drivers.TryGetValue(seed.Licence, out var driver)) continue;
            if (!deliveries.TryGetValue(seed.Delivery, out var delivery)) continue;

            db.FuelRecords.Add(new FuelRecord
            {
                VehicleID = vehicle.VehicleId,
                DriverID = driver.DriverId,
                DeliveryID = delivery.DeliveryId,
                FuelDate = today.AddDays(seed.DayOffset).AddHours(7),
                Quantity = seed.Quantity,
                Cost = seed.Cost,
                MileageAtRefuel = seed.Mileage,
                FuelStation = seed.Station
            });
        }

        await db.SaveChangesAsync();
        logger.LogInformation("Demo data: {Count} fuel records are ready.", seeds.Length);
    }

    // ------------------------------------------------------------ maintenance records

    private static async Task SeedMaintenanceAsync(
        ApplicationDbContext db,
        Dictionary<string, MaintenanceProvider> providers,
        Dictionary<string, Vehicle> vehicles,
        ILogger logger)
    {
        if (await db.MaintenanceRecords.AnyAsync())
        {
            logger.LogInformation("Demo data: maintenance records already exist, so none were added.");
            return;
        }

        // DayOffset is counted from today. Two records are still open, and one of them is
        // overdue, so the maintenance page and the dashboard have something to warn about.
        var seeds = new (string Plate, string Provider, MaintenanceType Type, int ScheduledDay,
            int? CompletedDay, decimal Cost, MaintenanceStatus Status, string Description)[]
        {
            ("CAI 2145", "Auto Service Egypt - Nasr City", MaintenanceType.RoutineService,
                -21, -20, 3200.00m, MaintenanceStatus.Completed,
                "Full service at 180,000 km: oil, filters and a brake check."),
            ("GIZ 3390", "El-Mohandes Workshop", MaintenanceType.OilChange,
                -13, -12, 950.00m, MaintenanceStatus.Completed,
                "Engine oil and oil filter."),
            ("CAI 5503", "Canter Care Center", MaintenanceType.Battery,
                -31, -30, 2750.00m, MaintenanceStatus.Completed,
                "Battery replaced after repeated starting problems."),
            ("ALX 4470", "El-Mohandes Workshop", MaintenanceType.Repair,
                -3, null, 0m, MaintenanceStatus.InProgress,
                "Gearbox noise when the van is loaded; the gearbox was opened for inspection."),
            ("ALX 6642", "Auto Service Egypt - Nasr City", MaintenanceType.Brakes,
                -4, null, 0m, MaintenanceStatus.Scheduled,
                "Front brake pads worn out; waiting for the parts."),
            ("CAI 7712", "Canter Care Center", MaintenanceType.Tires,
                5, null, 0m, MaintenanceStatus.Scheduled,
                "Two rear tyres due for replacement."),
            ("GIZ 1298", "Auto Service Egypt - Nasr City", MaintenanceType.Inspection,
                10, null, 0m, MaintenanceStatus.Scheduled,
                "Annual technical inspection.")
        };

        foreach (var seed in seeds)
        {
            if (!vehicles.TryGetValue(seed.Plate, out var vehicle)) continue;
            if (!providers.TryGetValue(seed.Provider, out var provider)) continue;

            var scheduled = DateOnly.FromDateTime(DateTime.Today.AddDays(seed.ScheduledDay));

            db.MaintenanceRecords.Add(new MaintenanceRecord
            {
                VehicleId = vehicle.VehicleId,
                ProviderId = provider.ProviderId,
                MaintenanceType = seed.Type,
                Description = seed.Description,
                ScheduledDate = scheduled,
                CompletionDate = seed.CompletedDay.HasValue
                    ? DateOnly.FromDateTime(DateTime.Today.AddDays(seed.CompletedDay.Value))
                    : null,
                Cost = seed.Cost,
                Status = seed.Status,
                CreatedAt = DateTime.UtcNow.AddDays(seed.ScheduledDay - 2)
            });
        }

        await db.SaveChangesAsync();
        logger.LogInformation("Demo data: {Count} maintenance records are ready.", seeds.Length);
    }

    // ---------------------------------------------------------------- expenses

    private static async Task SeedExpensesAsync(
        ApplicationDbContext db,
        string staffUserId,
        DateTime today,
        Dictionary<string, Vehicle> vehicles,
        Dictionary<string, Driver> drivers,
        Dictionary<string, Delivery> deliveries,
        ILogger logger)
    {
        if (await db.Expenses.AnyAsync())
        {
            logger.LogInformation("Demo data: expenses already exist, so none were added.");
            return;
        }

        var seeds = new (string Plate, string Licence, string Delivery, string Type, decimal Amount,
            int DayOffset, string Description)[]
        {
            ("CAI 2145", "CAI-2019-4471", "delivered1", "Fuel", 618.75m, -6,
                "Diesel, 45 L at TotalEnergies Nasr City."),
            ("GIZ 3390", "GIZ-2020-8823", "delivered2", "Fuel", 472.50m, -5,
                "Petrol, 30 L at ChillOut Maadi."),
            ("ALX 6642", "ALX-2018-1190", "delivered3", "Fuel", 756.25m, -4,
                "Diesel, 55 L at TAQA Sidi Gaber."),
            ("CAI 7712", "GIZ-2020-8823", "failed", "Tolls", 150.00m, -2,
                "Cairo-Fayoum desert road tolls."),
            ("CAI 7712", "GIZ-2020-8823", "failed", "Driver allowance", 400.00m, -2,
                "Night allowance for the Fayoum trip."),
            ("CAI 2145", "CAI-2019-4471", "delivered1", "Maintenance", 3200.00m, -20,
                "Routine service at Auto Service Egypt."),
            ("GIZ 3390", "GIZ-2020-8823", "delivered2", "Maintenance", 950.00m, -12,
                "Oil change at El-Mohandes Workshop."),
            ("ALX 6642", "ALX-2018-1190", "delivered3", "Insurance", 4800.00m, -25,
                "Annual commercial insurance premium."),
            ("CAI 2145", "CAI-2019-4471", "delivered1", "Licence renewal", 350.00m, -15,
                "Vehicle licence renewal fees."),
            ("GIZ 1298", "CAI-2019-4471", "delivered4", "Car wash", 120.00m, -3,
                "Wash before the laptop delivery.")
        };

        foreach (var seed in seeds)
        {
            if (!vehicles.TryGetValue(seed.Plate, out var vehicle)) continue;
            if (!drivers.TryGetValue(seed.Licence, out var driver)) continue;
            if (!deliveries.TryGetValue(seed.Delivery, out var delivery)) continue;

            db.Expenses.Add(new Expense
            {
                VehicleID = vehicle.VehicleId,
                DriverID = driver.DriverId,
                DeliveryID = delivery.DeliveryId,
                ApplicationUserID = staffUserId,
                ExpenseType = seed.Type,
                Amount = seed.Amount,
                ExpenseDate = today.AddDays(seed.DayOffset).AddHours(12),
                Description = seed.Description
            });
        }

        await db.SaveChangesAsync();
        logger.LogInformation("Demo data: {Count} expenses are ready.", seeds.Length);
    }

    // ---------------------------------------------------------------- complaints

    private static async Task SeedComplaintsAsync(
        ApplicationDbContext db,
        DateTime today,
        Dictionary<string, Vehicle> vehicles,
        Dictionary<string, Driver> drivers,
        Dictionary<string, Delivery> deliveries,
        ILogger logger)
    {
        if (await db.DriverComplaints.AnyAsync())
        {
            logger.LogInformation("Demo data: driver complaints already exist, so none were added.");
            return;
        }

        var seeds = new (string Licence, string Plate, string? Delivery, VehicleIssueType Issue,
            ComplaintSeverity Severity, ComplaintStatus Status, string Description, int DayOffset)[]
        {
            ("CAI-2017-6604", "ALX 4470", "failed", VehicleIssueType.Brakes, ComplaintSeverity.High,
                ComplaintStatus.Open,
                "Brake pedal feels soft when the van is loaded. Needs checking before the next long trip.", -2),
            ("GIZ-2020-8823", "GIZ 8821", null, VehicleIssueType.Cleanliness, ComplaintSeverity.Low,
                ComplaintStatus.Resolved,
                "Cargo area still dirty after the paint delivery; it was cleaned the same day.", -5),
            ("ALX-2018-1190", "CAI 5503", null, VehicleIssueType.Engine, ComplaintSeverity.Critical,
                ComplaintStatus.InReview,
                "Engine overheated on the Cairo-Alexandria road and the truck stopped. It was towed to the workshop.", -6)
        };

        foreach (var seed in seeds)
        {
            if (!vehicles.TryGetValue(seed.Plate, out var vehicle)) continue;
            if (!drivers.TryGetValue(seed.Licence, out var driver)) continue;

            int? deliveryId = null;

            if (seed.Delivery != null && deliveries.TryGetValue(seed.Delivery, out var delivery))
            {
                deliveryId = delivery.DeliveryId;
            }

            db.DriverComplaints.Add(new DriverComplaint
            {
                DriverId = driver.DriverId,
                VehicleId = vehicle.VehicleId,
                DeliveryId = deliveryId,
                IssueType = seed.Issue,
                Severity = seed.Severity,
                Status = seed.Status,
                Description = seed.Description,
                CreatedAt = today.AddDays(seed.DayOffset).AddHours(16)
            });
        }

        await db.SaveChangesAsync();
        logger.LogInformation("Demo data: {Count} driver complaints are ready.", seeds.Length);
    }
}
