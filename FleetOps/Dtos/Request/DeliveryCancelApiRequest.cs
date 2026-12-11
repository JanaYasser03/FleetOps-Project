using System.ComponentModel.DataAnnotations;

namespace FleetOps.Dtos.Request;

public class DeliveryCancelApiRequest
{
    [Required, StringLength(500)]
    public string Reason { get; set; } = string.Empty;
}
