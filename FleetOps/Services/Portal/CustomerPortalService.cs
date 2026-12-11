using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Services.Deliveries;
using FleetOps.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Services.Portal;

public interface ICustomerPortalService
{
    Task<Customer?> GetCustomerAsync(string userId, string? email);

    Task<CustomerDashboardViewModel> GetDashboardAsync(Customer customer);

    Task<List<Delivery>> GetDeliveriesAsync(
        int customerId,
        DeliveryStatus? status);

    Task<Delivery?> GetDeliveryAsync(
        int customerId,
        int deliveryId);

    Task<int> RequestDeliveryAsync(
        Customer customer,
        RequestDeliveryViewModel model,
        string userId);

    Task<bool> SubmitPaymentAsync(
        int customerId,
        int deliveryId,
        PaymentMethod method,
        string userId);

    Task<List<Payment>> GetCustomerPaymentsAsync(int customerId);

    Task<Payment?> GetCustomerPaymentAsync(
        int customerId,
        int paymentId);
}

public class CustomerPortalService : ICustomerPortalService
{
    private static readonly DeliveryStatus[] ActiveStatuses =
    {
        DeliveryStatus.Pending,
        DeliveryStatus.Assigned,
        DeliveryStatus.InTransit
    };

    private readonly ApplicationDbContext _db;
    private readonly IDeliveryService _deliveries;

    public CustomerPortalService(
        ApplicationDbContext db,
        IDeliveryService deliveries)
    {
        _db = db;
        _deliveries = deliveries;
    }

    public async Task<Customer?> GetCustomerAsync(
        string userId,
        string? email)
    {
        var customer = await _db.Customers
            .FirstOrDefaultAsync(c => c.ApplicationUserId == userId);

        if (customer != null || string.IsNullOrWhiteSpace(email))
            return customer;

        var mail = email.Trim().ToLower();

        customer = await _db.Customers.FirstOrDefaultAsync(c =>
            c.ApplicationUserId == null &&
            c.Email != null &&
            c.Email.ToLower() == mail);

        if (customer != null)
        {
            customer.ApplicationUserId = userId;

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return null;
            }
        }

        return customer;
    }

    public async Task<CustomerDashboardViewModel> GetDashboardAsync(
        Customer customer)
    {
        var mine = _db.Deliveries
            .AsNoTracking()
            .Where(d => d.CustomerId == customer.CustomerId);

        var counts = await mine
            .GroupBy(d => d.Status)
            .Select(g => new
            {
                Status = g.Key,
                Count = g.Count()
            })
            .ToListAsync();

        int Count(params DeliveryStatus[] statuses) =>
            counts.Where(c => statuses.Contains(c.Status))
                  .Sum(c => c.Count);

        var vm = new CustomerDashboardViewModel
        {
            Customer = customer,
            Active = Count(ActiveStatuses),
            Delivered = Count(DeliveryStatus.Delivered),
            Cancelled = Count(
                DeliveryStatus.Cancelled,
                DeliveryStatus.Failed),
            Total = counts.Sum(c => c.Count)
        };

        vm.Current = await mine
            .Where(d => ActiveStatuses.Contains(d.Status))
            .Include(d => d.Assignments)
                .ThenInclude(a => a.Driver)
            .Include(d => d.Assignments)
                .ThenInclude(a => a.Vehicle)
            .OrderByDescending(d => d.CreatedAt)
            .AsSplitQuery()
            .FirstOrDefaultAsync();

        vm.CurrentAssignment = vm.Current?.Assignments.FirstOrDefault(a =>
            a.Status == AssignmentStatus.Assigned ||
            a.Status == AssignmentStatus.InProgress);

        vm.Recent = await mine
            .OrderByDescending(d => d.ScheduledDate)
            .ThenByDescending(d => d.DeliveryId)
            .Take(10)
            .ToListAsync();

        return vm;
    }

    public async Task<List<Delivery>> GetDeliveriesAsync(
        int customerId,
        DeliveryStatus? status)
    {
        var query = _db.Deliveries
            .AsNoTracking()
            .Where(d => d.CustomerId == customerId);

        if (status.HasValue)
            query = query.Where(d => d.Status == status.Value);

        return await query
            .OrderByDescending(d => d.ScheduledDate)
            .ThenByDescending(d => d.DeliveryId)
            .ToListAsync();
    }

    public async Task<Delivery?> GetDeliveryAsync(
        int customerId,
        int deliveryId)
    {
        return await _db.Deliveries
            .AsNoTracking()
            .Include(d => d.Items)
            .Include(d => d.Assignments)
                .ThenInclude(a => a.Driver)
            .Include(d => d.Payments)
            .Include(d => d.Assignments)
                .ThenInclude(a => a.Vehicle)
            .Include(d => d.StatusHistory)
            .AsSplitQuery()
            .FirstOrDefaultAsync(d =>
                d.DeliveryId == deliveryId &&
                d.CustomerId == customerId);
    }

    public async Task<int> RequestDeliveryAsync(
        Customer customer,
        RequestDeliveryViewModel model,
        string userId)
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
                    UnitWeight = Math.Round(
                        totalWeight / quantity, 3)
                }
            }
        };

        return await _deliveries.CreateAsync(delivery, userId);
    }

    public async Task<bool> SubmitPaymentAsync(
        int customerId,
        int deliveryId,
        PaymentMethod method,
        string userId)
    {
        if (!Enum.IsDefined(typeof(PaymentMethod), method))
            return false;

        var delivery = await _db.Deliveries
            .FirstOrDefaultAsync(d =>
                d.DeliveryId == deliveryId &&
                d.CustomerId == customerId);

        if (delivery == null ||
            !delivery.TotalPrice.HasValue ||
            delivery.TotalPrice.Value <= 0)
        {
            return false;
        }

        var existingPayment = await _db.Payments
            .AnyAsync(p =>
                p.DeliveryId == deliveryId &&
                (p.Status == PaymentStatus.Pending ||
                 p.Status == PaymentStatus.Paid));

        if (existingPayment)
            return false;

        var payment = new Payment
        {
            DeliveryId = deliveryId,
            Amount = delivery.TotalPrice.Value,
            Method = method,
            Status = PaymentStatus.Pending,
            PaymentDate = DateTime.UtcNow,
            RecordedByUserId = userId
        };

        _db.Payments.Add(payment);

        await _db.SaveChangesAsync();

        return true;
    }

    public async Task<List<Payment>> GetCustomerPaymentsAsync(
        int customerId)
    {
        return await _db.Payments
            .AsNoTracking()
            .Include(p => p.Delivery)
            .Where(p =>
                p.Delivery != null &&
                p.Delivery.CustomerId == customerId)
            .OrderByDescending(p => p.PaymentDate)
            .ToListAsync();
    }

    public async Task<Payment?> GetCustomerPaymentAsync(
        int customerId,
        int paymentId)
    {
        return await _db.Payments
            .AsNoTracking()
            .Include(p => p.Delivery)
            .FirstOrDefaultAsync(p =>
                p.PaymentId == paymentId &&
                p.Delivery != null &&
                p.Delivery.CustomerId == customerId);
    }
}
