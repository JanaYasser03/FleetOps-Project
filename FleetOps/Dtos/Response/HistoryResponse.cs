using System.ComponentModel.DataAnnotations;
using FleetOps.Models;
using FleetOps.ViewModels;

namespace FleetOps.Dtos.Response;

public class HistoryResponse
{
    public string Status { get; set; } = string.Empty;
    public DateTime At { get; set; }
}
