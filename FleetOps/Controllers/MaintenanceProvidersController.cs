using FleetOps.Models;
using FleetOps.Services.Fleet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetOps.Controllers;

[Authorize(Roles = "Admin,FleetManager")]
public class MaintenanceProvidersController : Controller
{
    private readonly IMaintenanceProviderService _providers;

    public MaintenanceProvidersController(IMaintenanceProviderService providers)
    {
        _providers = providers;
    }

    public async Task<IActionResult> Index(string? search)
    {
        ViewData["Search"] = search;
        return View(await _providers.GetAllAsync(search));
    }

    public async Task<IActionResult> Details(int id)
    {
        var provider = await _providers.GetByIdAsync(id);
        if (provider == null) return NotFound();

        return View(provider);
    }

    public IActionResult Create()
    {
        return View(new MaintenanceProvider());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Name,ContactPerson,PhoneNumber,Email,Address,IsActive")] MaintenanceProvider provider)
    {
        if (!ModelState.IsValid) return View(provider);

        await _providers.CreateAsync(provider);
        TempData["Success"] = "Provider added successfully.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var provider = await _providers.GetByIdAsync(id);
        if (provider == null) return NotFound();

        return View(provider);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("ProviderId,Name,ContactPerson,PhoneNumber,Email,Address,IsActive")] MaintenanceProvider provider)
    {
        if (id != provider.ProviderId) return NotFound();

        if (!ModelState.IsValid) return View(provider);

        await _providers.UpdateAsync(provider);
        TempData["Success"] = "Provider updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _providers.DeleteAsync(id);

        if (deleted)
        {
            TempData["Success"] = "Provider deleted.";
        }
        else
        {
            TempData["Error"] = "This provider cannot be deleted because maintenance records use it.";
        }

        return RedirectToAction(nameof(Index));
    }
}