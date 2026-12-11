using System.ComponentModel.DataAnnotations;

namespace FleetOps.Dtos.Request;

public class FailDeliveryRequest
{
    [Required(ErrorMessage = "Please write why the delivery failed."), StringLength(500)]
    public string Reason { get; set; } = string.Empty;
}
