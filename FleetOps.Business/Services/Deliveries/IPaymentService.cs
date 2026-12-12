using FleetOps.Models;

namespace FleetOps.Services.Deliveries;

public interface IPaymentService
{
    Task<List<Payment>> GetAllAsync(int? deliveryId, PaymentStatus? status);
    Task<Payment?> GetByIdAsync(int id);
    Task<bool> DeliveryExistsAsync(int deliveryId);
    Task<bool> HasLivePaymentAsync(int deliveryId);
    Task<Payment> CreateAsync(Payment payment);
    Task<(bool Found, bool DeliveryFound)> UpdateAsync(
        int id, int deliveryId, decimal amount, PaymentMethod method, PaymentStatus status,
        DateTime? paymentDate, string? transactionReference, string? notes, string userId);
    Task<(bool Found, string? ConflictMessage)> DeleteAsync(int id, string userId);
}
