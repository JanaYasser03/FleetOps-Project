using System.ComponentModel.DataAnnotations;
using FleetOps.Models;
using FleetOps.ViewModels;

namespace FleetOps.Dtos.Request;

public class ComplaintStatusRequest
{
    public ComplaintStatus Status { get; set; }
}
