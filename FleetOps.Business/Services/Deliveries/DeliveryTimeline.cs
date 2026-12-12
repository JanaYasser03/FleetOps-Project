using FleetOps.Data;
using FleetOps.Models;

namespace FleetOps.Services.Deliveries;

/// <summary>
/// One timeline per delivery: status changes plus the things that change what the delivery costs
/// or who drives it (price edits, payment records, assignments). Those are stored as a history row
/// with the same previous and new status and a note, so the customer and the office see one story.
/// </summary>
public static class DeliveryTimeline
{
    public static void Note(ApplicationDbContext db, Delivery delivery, string userId, string note)
    {
        db.DeliveryStatusHistories.Add(new DeliveryStatusHistory
        {
            DeliveryId = delivery.DeliveryId,
            PreviousStatus = delivery.Status,
            NewStatus = delivery.Status,
            ChangedAt = DateTime.UtcNow,
            ChangedByUserId = userId,
            Notes = note.Trim()
        });
    }
}
