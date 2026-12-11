using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Controllers;

/// <summary>Office view of the vehicle issues that drivers report.</summary>
[Authorize(Roles = $"{FleetRoles.Admin},{FleetRoles.FleetManager},{FleetRoles.Dispatcher}")]
public class ComplaintsController : Controller
{
    private readonly ApplicationDbContext _db;

    public ComplaintsController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index(ComplaintStatus? status)
    {
        var query = _db.DriverComplaints.AsNoTracking()
            .Include(c => c.Driver).Include(c => c.Vehicle).Include(c => c.Delivery).AsQueryable();
        if (status.HasValue) query = query.Where(c => c.Status == status.Value);

        ViewData["Status"] = status;
        return View(await query.OrderByDescending(c => c.CreatedAt).ToListAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(int id, ComplaintStatus status)
    {
        var complaint = await _db.DriverComplaints.FindAsync(id);
        if (complaint == null) return NotFound();

        complaint.Status = status;
        await _db.SaveChangesAsync();
        TempData["Success"] = "Issue status updated.";
        return RedirectToAction(nameof(Index));
    }
}
