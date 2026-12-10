using FleetOps.Data;
using FleetOps.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FleetOps.Security;

namespace FleetOps.Controllers;

[Authorize(Roles = FleetRoles.StaffRoles)]
public class CustomersController : Controller
{
    private readonly ApplicationDbContext _context;

    public CustomersController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? search)
    {
        var customers = _context.Customers.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            customers = customers.Where(c =>
                c.FullName.Contains(search) ||
                (c.PhoneNumber != null && c.PhoneNumber.Contains(search)) ||
                (c.Email != null && c.Email.Contains(search)));
        }

        ViewData["Search"] = search;

        return View(await customers.ToListAsync());
    }

    public IActionResult Create()
    {
        return View(new Customer());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("FullName,PhoneNumber,Email,Address")] Customer customer)
    {
        if (!ModelState.IsValid) return View(customer);

        customer.FullName = customer.FullName.Trim();
        customer.PhoneNumber = customer.PhoneNumber.Trim();
        customer.Email = string.IsNullOrWhiteSpace(customer.Email) ? null : customer.Email.Trim();
        customer.Address = customer.Address.Trim();

        if (await _context.Customers.AnyAsync(c => c.PhoneNumber == customer.PhoneNumber))
        {
            ModelState.AddModelError(nameof(Customer.PhoneNumber), "A customer with this phone number already exists.");
            return View(customer);
        }

        customer.CreatedAt = DateTime.UtcNow;

        _context.Customers.Add(customer);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Customer added successfully.";
        return RedirectToAction(nameof(Details), new { id = customer.CustomerId });
    }

    public async Task<IActionResult> Details(int id)
    {
        var customer = await _context.Customers
            .Include(c => c.Deliveries)
            .FirstOrDefaultAsync(c => c.CustomerId == id);

        if (customer == null) return NotFound();

        return View(customer);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var customer = await _context.Customers.FindAsync(id);
        if (customer == null) return NotFound();

        return View(customer);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("CustomerId,FullName,PhoneNumber,Email,Address")] Customer customer)
    {
        if (id != customer.CustomerId) return NotFound();
        if (!ModelState.IsValid) return View(customer);

        var saved = await _context.Customers.FindAsync(id);
        if (saved == null) return NotFound();

        var phone = customer.PhoneNumber.Trim();

        if (await _context.Customers.AnyAsync(c => c.CustomerId != id && c.PhoneNumber == phone))
        {
            ModelState.AddModelError(nameof(Customer.PhoneNumber), "A customer with this phone number already exists.");
            return View(customer);
        }

        saved.FullName = customer.FullName.Trim();
        saved.PhoneNumber = phone;
        saved.Email = string.IsNullOrWhiteSpace(customer.Email) ? null : customer.Email.Trim();
        saved.Address = customer.Address.Trim();

        await _context.SaveChangesAsync();

        TempData["Success"] = "Customer updated successfully.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var customer = await _context.Customers.FindAsync(id);
        if (customer == null) return NotFound();

        if (await _context.Deliveries.AnyAsync(d => d.CustomerId == id))
        {
            TempData["Error"] = "This customer cannot be deleted because deliveries use them.";
            return RedirectToAction(nameof(Details), new { id });
        }

        _context.Customers.Remove(customer);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Customer deleted.";
        return RedirectToAction(nameof(Index));
    }
}
