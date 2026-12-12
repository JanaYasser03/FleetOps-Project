using FleetOps.Dtos.Request;
using FleetOps.Dtos.Response;
using FleetOps.Models;
using FleetOps.Security;
using FleetOps.Services.Fleet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetOps.Controllers.Api;

/// <summary>API twin of the office "Vehicle issues" page.</summary>
[ApiController]
[Route("api/complaints")]
[Authorize(Roles = $"{FleetRoles.Admin},{FleetRoles.FleetManager},{FleetRoles.Dispatcher}")]
public class ComplaintsApiController : ControllerBase
{
    private readonly IComplaintService _complaints;
    public ComplaintsApiController(IComplaintService complaints) => _complaints = complaints;

    /// <summary>List driver vehicle-issue reports, newest first.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<IssueResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<IssueResponse>>> GetAll(ComplaintStatus? status, int? vehicleId, int? driverId)
    {
        var list = await _complaints.GetFilteredAsync(status, vehicleId, driverId);
        return list.Select(IssueResponse.From).ToList();
    }

    /// <summary>Get one report.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(IssueResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IssueResponse>> Get(int id)
    {
        var c = await _complaints.GetByIdAsync(id);
        if (c is null) return NotFound();
        return IssueResponse.From(c);
    }

    /// <summary>Change the status of a report (Open, InReview, Resolved, Dismissed).</summary>
    [HttpPut("{id:int}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetStatus(int id, ComplaintStatusRequest request)
    {
        if (!await _complaints.SetStatusAsync(id, request.Status, request.ResolutionNotes)) return NotFound();
        return NoContent();
    }
}
