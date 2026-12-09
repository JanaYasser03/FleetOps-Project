using FleetOps.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace FleetOps.Controllers;

[Authorize]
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
