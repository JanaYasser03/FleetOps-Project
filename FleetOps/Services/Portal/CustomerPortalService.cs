using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Services.Deliveries;
using FleetOps.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Services.Portal;

public interface ICustomerPortalService
{
    /// <summary>Finds the customer record of a login account (links it by e-mail the first time).</summary>
    Task<Customer?> GetCustomerAsync(string userId, string? email);
    Task<CustomerDashboardViewModel> GetDashboardAsync(Customer customer);
    Task<List<Delivery>> GetDeliveriesAsync(int customerId, DeliveryStatus? status);
    Task<Delivery?> GetDeliveryAsync(int customerId, int deliveryId);
    Task<int> RequestDeliveryAsync(Customer customer, RequestDeliveryViewModel model, string userId);
}

public class CustomerPortalService : ICustomerPortalService
{
    private static readonly DeliveryStatus[] ActiveStatuses =
        { DeliveryStatus.Pending, DeliveryStatus.Assigned, DeliveryStatus.InTransit };

    private readonly ApplicationDbContext _db;
    private readonly IDeliveryService _deliveries;

    public CustomerPortalService(ApplicationDbContext db, IDeliveryService deliveries)
    {
        _db = db;
        _deliveries = deliveries;
    }

    public async Task<Customer?> GetCustomerAsync(string userId, string? email)
    {
        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.ApplicationUserId == userId);
        if (customer != null || string.IsNullOrWhiteSpace(email)) return customer;

        var mail = email.Trim().ToLower();
        customer = await _db.Customers.FirstOrDefaultAsync(c =>
            c.ApplicationUserId == null && c.Email != null && c.Email.ToLower() == mail);

        if (customer != null)
        {
            customer.ApplicationUserId = userId;
            try { await _db.SaveChangesAsync(); }
            catch (DbUpdateException) { return null; }   // account already linked elsewhere
        }
        return customer;
    }

    public async Task<CustomerDashboardViewModel> GetDashboardAsync(Customer customer)
    {
        var mine = _db.Deliveries.AsNoTracking().Where(d => d.CustomerId == customer.CustomerId);

        var counts = await mine.GroupBy(d => d.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        int Count(params DeliveryStatus[] s) => counts.Where(c => s.Contains(c.Status)).Sum(c => c.Count);

        var vm = new CustomerDashboardViewModel
        {
            Customer = customer,
            Active = Count(ActiveStatuses),
            Delivered = Count(DeliveryStatus.Delivered),
            // A failed delivery is not completed, so it is grouped with cancelled ones for the customer.
            Cancelled = Count(DeliveryStatus.Cancelled, DeliveryStatus.Failed),
            Total = counts.Sum(c => c.Count)
        };

        vm.Current = await mine
            .Where(d => ActiveStatuses.Contains(d.Status))
            .Include(d => d.Assignments).ThenInclude(a => a.Driver)
            .Include(d => d.Assignments).ThenInclude(a => a.Vehicle)
            .OrderByDescending(d => d.CreatedAt)
            .AsSplitQuery()
            .FirstOrDefaultAsync();

        vm.CurrentAssignment = vm.Current?.Assignments.FirstOrDefault(a =>
            a.Status == AssignmentStatus.Assigned || a.Status == AssignmentStatus.InProgress);

        vm.Recent = await mine
            .OrderByDescending(d => d.ScheduledDate).ThenByDescending(d => d.DeliveryId)
            .Take(10)
            .ToListAsync();

        return vm;
    }

    public async Task<List<Delivery>> GetDeliveriesAsync(int customerId, DeliveryStatus? status)
    {
        var query = _db.Deliveries.AsNoTracking().Where(d => d.CustomerId == customerId);
        if (status.HasValue) query = query.Where(d => d.Status == status.Value);

        return await query
            .OrderByDescending(d => d.ScheduledDate).ThenByDescending(d => d.DeliveryId)
            .ToListAsync();
    }

    public async Task<Delivery?> GetDeliveryAsync(int customerId, int deliveryId)
    {
        return await _db.Deliveries.AsNoTracking()
            .Include(d => d.Items)
            .Include(d => d.Assignments).ThenInclude(a => a.Driver)
            .Include(d => d.Assignments).ThenInclude(a => a.Vehicle)
            .Include(d => d.StatusHistory)
            .AsSplitQuery()
            .FirstOrDefaultAsync(d => d.DeliveryId == deliveryId && d.CustomerId == customerId);
    }

    public async Task<int> RequestDeliveryAsync(Customer customer, RequestDeliveryViewModel model, string userId)
    {
        var quantity = Math.Max(1, model.Quantity);
        var totalWeight = model.TotalWeight ?? 0m;

        var delivery = new Delivery
        {
            CustomerId = customer.CustomerId,
            PickupAddress = model.PickupAddress.Trim(),
            DeliveryAddress = model.DeliveryAddress.Trim(),
            ScheduledDate = model.ScheduledDate ?? DateTime.Today,
            Priority = model.Priority,
            RequiredCapacity = totalWeight,
            DurationHours = DeliveryService.DefaultDurationHours,
            Items =
            {
                new DeliveryItem
                {
                    ItemName = model.ItemName.Trim(),
                    Quantity = quantity,
                    UnitWeight = Math.Round(totalWeight / quantity, 3)
                }
            }
        };

        return await _deliveries.CreateAsync(delivery, userId);
    }
}
