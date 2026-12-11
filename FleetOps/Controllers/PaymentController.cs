using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace FleetOps.Controllers;

[Authorize(Roles = FleetRoles.Admin + "," +FleetRoles.FleetManager + "," + FleetRoles.Dispatcher)]
public class PaymentsController : Controller
{
    private readonly ApplicationDbContext _context;

    public PaymentsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var payments = await _context.Payments
            .Include(p => p.Delivery)
                .ThenInclude(d => d!.Customer)
            .OrderByDescending(p => p.PaymentDate)
            .ToListAsync();

        return View(payments);
    }

    public async Task<IActionResult> Details(int id)
    {
        var payment = await _context.Payments
            .Include(p => p.Delivery)
                .ThenInclude(d => d!.Customer)
            .FirstOrDefaultAsync(p => p.PaymentId == id);

        if (payment == null)
            return NotFound();

        return View(payment);
    }

    [Authorize(Roles = FleetRoles.Admin)]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await LoadDeliveriesAsync();
        return View(new Payment { PaymentDate = DateTime.Today });
    }

    [Authorize(Roles = FleetRoles.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("DeliveryId,Amount,Method,Status,PaymentDate,TransactionReference,Notes")]
        Payment payment)
    {
        if (!await _context.Deliveries
                .AnyAsync(d => d.DeliveryId == payment.DeliveryId))
        {
            ModelState.AddModelError(
                nameof(payment.DeliveryId), "Please select a valid delivery.");
        }

        if (!ModelState.IsValid)
        {
            await LoadDeliveriesAsync();
            return View(payment);
        }

        payment.RecordedByUserId =
            User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        _context.Payments.Add(payment);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Payment recorded successfully.";

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = FleetRoles.Admin)]
    public async Task<IActionResult> Edit(int id)
    {
        var payment = await _context.Payments.FindAsync(id);

        if (payment == null)
            return NotFound();

        await LoadDeliveriesAsync();
        return View(payment);
    }

    [Authorize(Roles = FleetRoles.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("PaymentId,DeliveryId,Amount,Method,Status,PaymentDate,TransactionReference,Notes")]
        Payment updatedPayment)
    {
        if (id != updatedPayment.PaymentId)
            return BadRequest();

        var payment = await _context.Payments.FindAsync(id);

        if (payment == null)
            return NotFound();

        if (!await _context.Deliveries
                .AnyAsync(d => d.DeliveryId == updatedPayment.DeliveryId))
        {
            ModelState.AddModelError(
                nameof(updatedPayment.DeliveryId), "Please select a valid delivery.");
        }

        if (!ModelState.IsValid)
        {
            await LoadDeliveriesAsync();
            return View(updatedPayment);
        }

        payment.DeliveryId = updatedPayment.DeliveryId;
        payment.Amount = updatedPayment.Amount;
        payment.Method = updatedPayment.Method;
        payment.Status = updatedPayment.Status;
        payment.PaymentDate = updatedPayment.PaymentDate;
        payment.TransactionReference = updatedPayment.TransactionReference;
        payment.Notes = updatedPayment.Notes;

        await _context.SaveChangesAsync();

        TempData["Success"] = "Payment updated successfully.";

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = FleetRoles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var payment = await _context.Payments
            .Include(p => p.Delivery)
            .FirstOrDefaultAsync(p => p.PaymentId == id);

        if (payment == null)
            return NotFound();

        return View(payment);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = FleetRoles.Admin)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var payment = await _context.Payments.FindAsync(id);

        if (payment == null)
            return NotFound();

        _context.Payments.Remove(payment);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Payment deleted successfully.";

        return RedirectToAction(nameof(Index));
    }

    private async Task LoadDeliveriesAsync()
    {
        ViewBag.Deliveries = new SelectList(
            await _context.Deliveries
                .Include(d => d.Customer)
                .OrderByDescending(d => d.CreatedAt)
                .Select(d => new
                {
                    d.DeliveryId,
                    Display = "Delivery #" + d.DeliveryId +
                              " - " + d.Customer!.FullName
                })
                .ToListAsync(),
            "DeliveryId",
            "Display");
    }
}

