using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Services.Deliveries;
using FleetOps.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Services.Portal;

public interface ICustomerPortalService
{
    /// <summary>
    /// Finds the customer record of a login account. Links an existing unlinked record by e-mail,
    /// and creates a fresh record when the account has none, so a brand new customer always lands
    /// on a working dashboard.
    /// </summary>
    Task<Customer?> GetCustomerAsync(ApplicationUser user);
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

    /// <summary>
    /// Creates the delivery and its Paid payment together, so a customer request only becomes a
    /// live order once it is paid for. Returns null when the governorate has no price.
    /// </summary>
    Task<int?> SubmitPaidRequestAsync(
        Customer customer,
        RequestDeliveryViewModel model,
        PaymentMethod method,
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

    Task<HashSet<int>> GetPaidOrPendingDeliveryIdsAsync(IEnumerable<int> deliveryIds);

    Task<(bool Found, string? ConflictMessage, string? GovernorateError, Delivery? Updated)> UpdatePendingDeliveryAsync(
        int customerId, int deliveryId, RequestDeliveryViewModel model, string userId);

    /// <summary>
    /// Cancels a customer's own delivery while it is still Pending. Works whether or not the delivery
    /// has been paid, because a customer request is paid the moment it is created. Returns the amount
    /// that has to be refunded by hand (there is no online payment gateway).
    /// </summary>
    Task<(bool Found, string? ConflictMessage, decimal RefundAmount)> CancelPendingDeliveryAsync(
        int customerId, int deliveryId, string userId);

    Task<Payment?> GetLatestPaymentForDeliveryAsync(int deliveryId);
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
    private readonly IDeliveryPricing _pricing;

    public CustomerPortalService(
        ApplicationDbContext db,
        IDeliveryService deliveries,
        IDeliveryPricing pricing)
    {
        _db = db;
        _deliveries = deliveries;
        _pricing = pricing;
    }

    public async Task<Customer?> GetCustomerAsync(ApplicationUser user)
    {
        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.ApplicationUserId == user.Id);
        if (customer != null) return customer;

        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            var mail = user.Email.Trim().ToLower();
            customer = await _db.Customers.FirstOrDefaultAsync(c =>
                c.ApplicationUserId == null && c.Email != null && c.Email.ToLower() == mail);

            if (customer != null)
            {
                customer.ApplicationUserId = user.Id;
                try { await _db.SaveChangesAsync(); }
                catch (DbUpdateException) { return null; }   // account already linked elsewhere
                return customer;
            }
        }

        // No customer record for this login yet (for example an account created by the fleet team).
        // Create one so the customer has their own dashboard, deliveries list and request form.
        var created = new Customer
        {
            FullName = string.IsNullOrWhiteSpace(user.FullName)
                ? (user.Email ?? "Customer")
                : user.FullName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber ?? string.Empty,
            Address = string.Empty,
            ApplicationUserId = user.Id,
            CreatedAt = DateTime.UtcNow
        };

        _db.Customers.Add(created);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return null;
        }

        return created;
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
            Governorate = model.Governorate.Trim(),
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

    public async Task<int?> SubmitPaidRequestAsync(
        Customer customer,
        RequestDeliveryViewModel model,
        PaymentMethod method,
        string userId)
    {
        if (!Enum.IsDefined(typeof(PaymentMethod), method))
            return null;

        // The price comes from the governorate, checked again here so a tampered form cannot submit for free.
        var price = _pricing.PriceFor(model.Governorate);

        if (price == null || price <= 0)
            return null;

        var quantity = Math.Max(1, model.Quantity);
        var totalWeight = model.TotalWeight ?? 0m;

        var delivery = new Delivery
        {
            CustomerId = customer.CustomerId,
            PickupAddress = model.PickupAddress.Trim(),
            DeliveryAddress = model.DeliveryAddress.Trim(),
            ScheduledDate = model.ScheduledDate ?? DateTime.Today,
            Priority = model.Priority,
            Governorate = model.Governorate.Trim(),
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

        var id = await _deliveries.CreateAsync(delivery, userId);

        _db.Payments.Add(new Payment
        {
            DeliveryId = id,
            Amount = price.Value,
            Method = method,
            Status = PaymentStatus.Paid,
            PaymentDate = DateTime.UtcNow,
            RecordedByUserId = userId
        });

        await _db.SaveChangesAsync();

        return id;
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
            // The customer pays online here, so the payment is recorded as Paid straight away.
            // Staff recording a payment by hand (Payments > Record payment) still choose the status.
            Status = PaymentStatus.Paid,
            PaymentDate = DateTime.UtcNow,
            RecordedByUserId = userId
        };

        _db.Payments.Add(payment);

        DeliveryTimeline.Note(_db, delivery, userId,
            $"Customer paid {payment.Amount:0.##} EGP by {method}.");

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

    public async Task<HashSet<int>> GetPaidOrPendingDeliveryIdsAsync(IEnumerable<int> deliveryIds)
    {
        var ids = deliveryIds.ToList();
        if (ids.Count == 0) return new HashSet<int>();

        // A cancelled delivery is not a paid delivery any more: the money is waiting to be refunded,
        // so it must not show up as paid on the customer's rows.
        var paidIds = await _db.Payments.AsNoTracking()
            .Where(p => ids.Contains(p.DeliveryId)
                     && (p.Status == PaymentStatus.Paid || p.Status == PaymentStatus.Pending)
                     && p.Delivery!.Status != DeliveryStatus.Cancelled)
            .Select(p => p.DeliveryId)
            .Distinct()
            .ToListAsync();

        return paidIds.ToHashSet();
    }

    public async Task<(bool Found, string? ConflictMessage, string? GovernorateError, Delivery? Updated)> UpdatePendingDeliveryAsync(
        int customerId, int deliveryId, RequestDeliveryViewModel model, string userId)
    {
        var delivery = await _db.Deliveries
            .Include(d => d.Items)
            .FirstOrDefaultAsync(d => d.DeliveryId == deliveryId && d.CustomerId == customerId);

        if (delivery == null) return (false, null, null, null);
        if (delivery.Status != DeliveryStatus.Pending)
            return (true, "Only pending deliveries can be edited.", null, null);

        var alreadyPaid = await _db.Payments.AnyAsync(p =>
            p.DeliveryId == deliveryId && (p.Status == PaymentStatus.Paid || p.Status == PaymentStatus.Pending));
        if (alreadyPaid)
            return (true, "This delivery is already paid, so it can no longer be changed. Ask the office to change it for you.", null, null);

        var oldPrice = delivery.TotalPrice;
        var oldGovernorate = delivery.Governorate;

        delivery.PickupAddress = model.PickupAddress.Trim();
        delivery.DeliveryAddress = model.DeliveryAddress.Trim();
        if (model.ScheduledDate.HasValue) delivery.ScheduledDate = model.ScheduledDate.Value;
        delivery.Priority = model.Priority;
        delivery.Governorate = model.Governorate.Trim();
        var totalWeight = model.TotalWeight ?? 1m;
        delivery.RequiredCapacity = totalWeight;

        var newPrice = _pricing.PriceFor(delivery);
        if (newPrice == null)
            return (true, null, "This governorate has no price.", null);

        delivery.TotalPrice = newPrice;

        var unitWeight = model.Quantity > 0 ? totalWeight / model.Quantity : totalWeight;
        var firstItem = delivery.Items.FirstOrDefault();
        if (firstItem != null)
        {
            firstItem.ItemName = model.ItemName.Trim();
            firstItem.Quantity = model.Quantity;
            firstItem.UnitWeight = unitWeight;
        }
        else
        {
            delivery.Items.Add(new DeliveryItem
            {
                ItemName = model.ItemName.Trim(),
                Quantity = model.Quantity,
                UnitWeight = unitWeight
            });
        }

        if (oldPrice != delivery.TotalPrice || !string.Equals(oldGovernorate, delivery.Governorate, StringComparison.OrdinalIgnoreCase))
        {
            DeliveryTimeline.Note(_db, delivery, userId,
                $"Price changed from {oldPrice:0.##} EGP ({oldGovernorate}) to {delivery.TotalPrice:0.##} EGP ({delivery.Governorate}).");
        }

        await _db.SaveChangesAsync();
        return (true, null, null, delivery);
    }

    public async Task<(bool Found, string? ConflictMessage, decimal RefundAmount)> CancelPendingDeliveryAsync(
        int customerId, int deliveryId, string userId)
    {
        var delivery = await _db.Deliveries
            .FirstOrDefaultAsync(d => d.DeliveryId == deliveryId && d.CustomerId == customerId);

        if (delivery == null) return (false, null, 0m);

        if (delivery.Status != DeliveryStatus.Pending)
        {
            return (true,
                $"This delivery is already {delivery.Status}, so it can no longer be cancelled. Please call the office.", 0m);
        }

        // A customer request is paid as soon as it is created, so the refund has to be reported
        // rather than processed: there is no online gateway to send the money back.
        var refund = await _db.Payments
            .Where(p => p.DeliveryId == deliveryId && p.Status == PaymentStatus.Paid)
            .SumAsync(p => (decimal?)p.Amount) ?? 0m;

        var note = refund > 0
            ? $"Cancelled by customer. Refund needed: {refund:0.##} EGP (paid online, refund by hand, no gateway)."
            : "Cancelled by customer.";

        var error = await _deliveries.CancelAsync(deliveryId, userId, note);
        if (error != null) return (true, error, 0m);

        return (true, null, refund);
    }

    public async Task<Payment?> GetLatestPaymentForDeliveryAsync(int deliveryId)
    {
        return await _db.Payments.AsNoTracking()
            .Where(p => p.DeliveryId == deliveryId)
            .OrderByDescending(p => p.PaymentId)
            .FirstOrDefaultAsync();
    }
}
