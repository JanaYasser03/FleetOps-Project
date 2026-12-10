using FleetOps.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using FleetOps.Security;

namespace FleetOps.Controllers;

[Authorize(Roles = FleetRoles.StaffRoles)]
public class DashboardController : Controller
{
    public IActionResult Index()
    {
        // Customers and drivers have their own dashboards; everyone else sees the staff overview.
        if (User.IsInRole(FleetRoles.Customer)) return RedirectToAction("Index", "CustomerPortal");
        if (User.IsInRole(FleetRoles.Driver)) return RedirectToAction("Index", "DriverPortal");
        return View();
    }
}
