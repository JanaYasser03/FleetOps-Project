using System.ComponentModel.DataAnnotations;
using FleetOps.Models;
using FleetOps.ViewModels;

namespace FleetOps.Dtos.Response;

public class DeliveryApiDetails : DeliveryApiResponse
{
    public List<DeliveryItemApiResponse> Items { get; set; } = new();
    public DeliveryAssignmentApiResponse? Assignment { get; set; }
    public List<DeliveryHistoryApiResponse> History { get; set; } = new();
}
