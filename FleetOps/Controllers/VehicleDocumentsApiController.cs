using FleetOps.Dtos.Request;
using FleetOps.Dtos.Response;
using FleetOps.Models;
using FleetOps.Services.Fleet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetOps.Controllers.Api;

[ApiController]
[Route("api/vehicle-documents")]
[Authorize(Roles = "Admin,FleetManager")]
public class VehicleDocumentsApiController : ControllerBase
{
    private readonly IVehicleDocumentService _documents;

    public VehicleDocumentsApiController(IVehicleDocumentService documents)
    {
        _documents = documents;
    }

    [HttpGet]
    public async Task<ActionResult<List<VehicleDocumentDto>>> GetAll(
        int? vehicleId, DocumentType? type, int? expiringInDays)
    {
        var documents = await _documents.GetFilteredAsync(vehicleId, type, expiringInDays);
        return documents.Select(ToDto).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<VehicleDocumentDto>> Get(int id)
    {
        var document = await _documents.GetByIdAsync(id);
        if (document == null) return NotFound();

        return ToDto(document);
    }

    [HttpPost]
    public async Task<ActionResult<VehicleDocumentDto>> Create(CreateVehicleDocumentDto input)
    {
        if (!await _documents.VehicleExistsAsync(input.VehicleId))
        {
            ModelState.AddModelError(nameof(input.VehicleId), "There is no vehicle with this id.");
        }

        if (input.ExpiryDate < input.IssueDate)
        {
            ModelState.AddModelError(nameof(input.ExpiryDate), "Expiry date must be on or after the issue date.");
        }

        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        var document = new VehicleDocument
        {
            VehicleId = input.VehicleId,
            DocumentType = input.DocumentType,
            DocumentNumber = input.DocumentNumber.Trim(),
            IssueDate = input.IssueDate,
            ExpiryDate = input.ExpiryDate,
            DocumentReference = input.DocumentReference
        };

        await _documents.CreateAsync(document);

        var created = await _documents.GetByIdAsync(document.DocumentId);
        return CreatedAtAction(nameof(Get), new { id = created!.DocumentId }, ToDto(created));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateVehicleDocumentDto input)
    {
        var document = await _documents.GetByIdAsync(id);
        if (document == null) return NotFound();

        if (input.ExpiryDate < input.IssueDate)
        {
            ModelState.AddModelError(nameof(input.ExpiryDate), "Expiry date must be on or after the issue date.");
            return ValidationProblem(ModelState);
        }

        document.DocumentType = input.DocumentType;
        document.DocumentNumber = input.DocumentNumber.Trim();
        document.IssueDate = input.IssueDate;
        document.ExpiryDate = input.ExpiryDate;
        document.DocumentReference = input.DocumentReference;

        await _documents.UpdateAsync(document);

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var document = await _documents.GetByIdAsync(id);
        if (document == null) return NotFound();

        await _documents.DeleteAsync(id);

        return NoContent();
    }


    private static VehicleDocumentDto ToDto(VehicleDocument document) => new()
    {
        DocumentId = document.DocumentId,
        VehicleId = document.VehicleId,
        VehiclePlateNumber = document.Vehicle?.PlateNumber,
        DocumentType = document.DocumentType,
        DocumentNumber = document.DocumentNumber,
        IssueDate = document.IssueDate,
        ExpiryDate = document.ExpiryDate,
        DocumentReference = document.DocumentReference,
        IsExpired = document.IsExpired,
        IsExpiringSoon = document.IsExpiringSoon
    };
}
