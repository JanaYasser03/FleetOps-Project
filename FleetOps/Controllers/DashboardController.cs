using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace FleetOps.Controllers;

[Authorize]
public class DashboardController : Controller
{
    public IActionResult Index() => View();
}
