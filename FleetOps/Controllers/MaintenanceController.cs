using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetOps.Controllers;

[Authorize]
public class MaintenanceController : Controller
{
    public IActionResult Index() => View();
}
