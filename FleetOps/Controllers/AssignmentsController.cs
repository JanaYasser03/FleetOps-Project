using FleetOps.Data;
using FleetOps.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FleetOps.Security;

namespace FleetOps.Controllers;

[Authorize(Roles = FleetRoles.StaffRoles)]
public class AssignmentsController : Controller
{
    private readonly ApplicationDbContext _context;

    public AssignmentsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(AssignmentStatus? status)
    {
        var assignments = _context.DeliveryAssignments
            .Include(a => a.Delivery)
            .Include(a => a.Vehicle)
            .Include(a => a.Driver)
            .AsQueryable();

        if (status.HasValue)
        {
            assignments = assignments.Where(a => a.Status == status.Value);
        }

        ViewData["Status"] = status;

        var result = await assignments
            .OrderByDescending(a => a.AssignedAt)
            .ToListAsync();

        return View(result);
    }
}
