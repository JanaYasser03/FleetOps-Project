using System.ComponentModel.DataAnnotations;
using FleetOps.Models;
using FleetOps.ViewModels;

namespace FleetOps.Dtos.Response;

public class ShiftResponse
{
    public int ShiftId { get; set; }
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public string Status { get; set; } = string.Empty;

    public static ShiftResponse From(DriverShift s) => new()
    {
        ShiftId = s.ShiftId, Start = s.StartTime, End = s.EndTime, Status = s.Status.ToString()
    };
}
