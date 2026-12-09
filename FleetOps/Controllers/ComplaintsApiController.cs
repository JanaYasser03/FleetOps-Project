using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Controllers.Api;

/// <summary>API twin of the office "Vehicle issues" page.</summary>
[ApiController]
[Route("api/complaints")]
[Authorize(Roles = $"{FleetRoles.Admin},{FleetRoles.FleetManager},{FleetRoles.Dispatcher}")]
public class ComplaintsApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public ComplaintsApiController(ApplicationDbContext db) => _db = db;

    /// <summary>List driver vehicle-issue reports, newest first.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<IssueResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<IssueResponse>>> GetAll(ComplaintStatus? status, int? vehicleId, int? driverId)
    {
        var query = _db.DriverComplaints.AsNoTracking().Include(c => c.Vehicle).AsQueryable();
        if (status.HasValue) query = query.Where(c => c.Status == status.Value);
        if (vehicleId.HasValue) query = query.Where(c => c.VehicleId == vehicleId);
        if (driverId.HasValue) query = query.Where(c => c.DriverId == driverId);

        var list = await query.OrderByDescending(c => c.CreatedAt).ToListAsync();
        return list.Select(IssueResponse.From).ToList();
    }

    /// <summary>Get one report.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(IssueResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IssueResponse>> Get(int id)
    {
        var c = await _db.DriverComplaints.AsNoTracking().Include(x => x.Vehicle)
            .FirstOrDefaultAsync(x => x.ComplaintId == id);
        if (c is null) return NotFound();
        return IssueResponse.From(c);
    }

    /// <summary>Change the status of a report (Open, InReview, Resolved, Dismissed).</summary>
    [HttpPut("{id:int}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetStatus(int id, ComplaintStatusRequest request)
    {
        var complaint = await _db.DriverComplaints.FindAsync(id);
        if (complaint is null) return NotFound();

        complaint.Status = request.Status;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

public class ComplaintStatusRequest
{
    public ComplaintStatus Status { get; set; }
}
