using FleetOps.Models;

namespace FleetOps.Business.Dtos;

/// <summary>What the customer portal dashboard shows for one customer.</summary>
public class CustomerPortalDashboard
{
    public Customer Customer { get; set; } = null!;
    public int Active { get; set; }
    public int Delivered { get; set; }
    public int Cancelled { get; set; }
    public int Total { get; set; }

    /// <summary>The latest delivery that is still Pending, Assigned or In transit.</summary>
    public Delivery? Current { get; set; }
    public DeliveryAssignment? CurrentAssignment { get; set; }

    public List<Delivery> Recent { get; set; } = new();
}
