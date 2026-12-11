using System.ComponentModel.DataAnnotations;

namespace FleetOps.Dtos.Request;

public class UpdateExpenseDto
{
    [Required, StringLength(50)]
    public string ExpenseType { get; set; } = string.Empty;

    [Range(0.01, 99999999.99)]
    public decimal Amount { get; set; }

    public DateTime ExpenseDate { get; set; }

    [StringLength(1000)]
    public string? Description { get; set; }
}
