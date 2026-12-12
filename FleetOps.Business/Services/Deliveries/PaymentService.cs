using FleetOps.Data;
using FleetOps.Models;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Services.Deliveries;

public class PaymentService : IPaymentService
{
    private readonly ApplicationDbContext _db;

    public PaymentService(ApplicationDbContext db) => _db = db;

    public async Task<List<Payment>> GetAllAsync(int? deliveryId, PaymentStatus? status)
    {
        var query = _db.Payments.AsNoTracking()
            .Include(p => p.Delivery)
                .ThenInclude(d => d!.Customer)
            .AsQueryable();

        if (deliveryId.HasValue) query = query.Where(p => p.DeliveryId == deliveryId.Value);
        if (status.HasValue) query = query.Where(p => p.Status == status.Value);

        return await query
            .OrderByDescending(p => p.PaymentDate)
            .ThenByDescending(p => p.PaymentId)
            .ToListAsync();
    }

    public async Task<Payment?> GetByIdAsync(int id)
    {
        return await _db.Payments.AsNoTracking()
            .Include(p => p.Delivery)
                .ThenInclude(d => d!.Customer)
            .FirstOrDefaultAsync(p => p.PaymentId == id);
    }

    public async Task<bool> DeliveryExistsAsync(int deliveryId)
        => await _db.Deliveries.AnyAsync(d => d.DeliveryId == deliveryId);

    public async Task<bool> HasLivePaymentAsync(int deliveryId)
        => await _db.Payments.AnyAsync(p =>
            p.DeliveryId == deliveryId
            && (p.Status == PaymentStatus.Paid || p.Status == PaymentStatus.Pending)
            // The payment of a cancelled delivery is no longer live: it is waiting to be refunded.
            && p.Delivery!.Status != DeliveryStatus.Cancelled);

    public async Task<Payment> CreateAsync(Payment payment)
    {
        _db.Payments.Add(payment);

        var delivery = await _db.Deliveries.FirstAsync(d => d.DeliveryId == payment.DeliveryId);
        DeliveryTimeline.Note(_db, delivery, payment.RecordedByUserId!,
            $"Payment recorded: {payment.Amount:0.##} EGP by {payment.Method} ({payment.Status}).");

        await _db.SaveChangesAsync();
        return (await GetByIdAsync(payment.PaymentId))!;
    }

    public async Task<(bool Found, bool DeliveryFound)> UpdateAsync(
        int id, int deliveryId, decimal amount, PaymentMethod method, PaymentStatus status,
        DateTime? paymentDate, string? transactionReference, string? notes, string userId)
    {
        var payment = await _db.Payments.FindAsync(id);
        if (payment is null) return (false, false);

        if (!await _db.Deliveries.AnyAsync(d => d.DeliveryId == deliveryId))
            return (true, false);

        var before = $"{payment.Amount:0.##} EGP by {payment.Method} ({payment.Status})";

        payment.DeliveryId = deliveryId;
        payment.Amount = amount;
        payment.Method = method;
        payment.Status = status;
        payment.PaymentDate = paymentDate ?? payment.PaymentDate;
        payment.TransactionReference = transactionReference?.Trim();
        payment.Notes = notes?.Trim();

        var delivery = await _db.Deliveries.FirstAsync(d => d.DeliveryId == payment.DeliveryId);
        DeliveryTimeline.Note(_db, delivery, userId,
            $"Payment changed from {before} to {payment.Amount:0.##} EGP by {payment.Method} ({payment.Status}).");

        await _db.SaveChangesAsync();
        return (true, true);
    }

    public async Task<(bool Found, string? ConflictMessage)> DeleteAsync(int id, string userId)
    {
        var payment = await _db.Payments.FindAsync(id);
        if (payment is null) return (false, null);

        var delivery = await _db.Deliveries.FirstOrDefaultAsync(d => d.DeliveryId == payment.DeliveryId);
        if (delivery is null) return (false, null);

        // Pending: the delivery has not been confirmed yet. Cancelled: nothing will be delivered, so the
        // payment record can go once the money has been handed back.
        if (delivery.Status != DeliveryStatus.Pending && delivery.Status != DeliveryStatus.Cancelled)
        {
            return (true,
                $"This payment belongs to a delivery that is already {delivery.Status}. It cannot be deleted, because the delivery " +
                "would be left without the payment that confirms it. Cancel the delivery first, or change the payment instead of deleting it.");
        }

        DeliveryTimeline.Note(_db, delivery, userId,
            $"Payment deleted: {payment.Amount:0.##} EGP by {payment.Method} ({payment.Status}).");

        _db.Payments.Remove(payment);
        await _db.SaveChangesAsync();
        return (true, null);
    }
}
