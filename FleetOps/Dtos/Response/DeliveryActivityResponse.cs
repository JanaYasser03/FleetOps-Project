using System.ComponentModel.DataAnnotations;
using FleetOps.Models;
using FleetOps.ViewModels;

namespace FleetOps.Dtos.Response;

public class DeliveryActivityResponse
{
    public DateTime Date { get; set; }
    public string DayLabel { get; set; } = string.Empty;
    public int DeliveredCount { get; set; }
    public int InProgressCount { get; set; }
}
