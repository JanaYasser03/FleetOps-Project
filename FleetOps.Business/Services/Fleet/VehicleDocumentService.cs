using FleetOps.Data;
using FleetOps.Models;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Services.Fleet;

public class VehicleDocumentService : IVehicleDocumentService
{
    private readonly ApplicationDbContext _db;

    public VehicleDocumentService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<VehicleDocument>> GetFilteredAsync(int? vehicleId, DocumentType? type, int? expiringInDays)
    {
        var query = _db.VehicleDocuments
            .Include(d => d.Vehicle)
            .AsQueryable();

        if (vehicleId.HasValue)
            query = query.Where(d => d.VehicleId == vehicleId.Value);

        if (type.HasValue)
            query = query.Where(d => d.DocumentType == type.Value);

        if (expiringInDays.HasValue)
        {
            var limit = DateOnly.FromDateTime(DateTime.Today.AddDays(expiringInDays.Value));
            query = query.Where(d => d.ExpiryDate <= limit);
        }

        return await query.OrderBy(d => d.ExpiryDate).ToListAsync();
    }

    public async Task<bool> VehicleExistsAsync(int vehicleId)
        => await _db.Vehicles.AnyAsync(v => v.VehicleId == vehicleId);

    public async Task<VehicleDocument?> GetByIdAsync(int id)
    {
        return await _db.VehicleDocuments
            .Include(d => d.Vehicle)
            .FirstOrDefaultAsync(d => d.DocumentId == id);
    }

    public async Task CreateAsync(VehicleDocument document)
    {
        _db.VehicleDocuments.Add(document);
        await _db.SaveChangesAsync();
    }

    public async Task UpdateAsync(VehicleDocument document)
    {
        var saved = await _db.VehicleDocuments.FindAsync(document.DocumentId);
        if (saved == null) return;

        saved.DocumentType = document.DocumentType;
        saved.DocumentNumber = document.DocumentNumber;
        saved.IssueDate = document.IssueDate;
        saved.ExpiryDate = document.ExpiryDate;
        saved.DocumentReference = document.DocumentReference;

        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var document = await _db.VehicleDocuments.FindAsync(id);
        if (document == null) return;

        _db.VehicleDocuments.Remove(document);
        await _db.SaveChangesAsync();
    }

    public async Task<List<VehicleDocument>> GetExpiringAsync(int withinDays)
    {
        var limit = FleetRules.Today.AddDays(withinDays);

        return await _db.VehicleDocuments
            .Include(d => d.Vehicle)
            .Where(d => d.ExpiryDate <= limit)
            .OrderBy(d => d.ExpiryDate)
            .ToListAsync();
    }
}
