using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetOps.Controllers;

[Authorize]
public class FuelController : Controller
{
    public IActionResult Index() => View();
}
