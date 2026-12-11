using FleetOps.Dtos.Response;
using FleetOps.Security;
using FleetOps.Services.Deliveries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetOps.Controllers.Api;

/// <summary>The fixed price list: one flat price per governorate, no weight and no distance.</summary>
[ApiController]
[Route("api/pricing")]
[Produces("application/json")]
[Authorize(Roles = FleetRoles.StaffRoles + ",Customer")]
public class PricingApiController : ControllerBase
{
    private readonly IDeliveryPricing _pricing;

    public PricingApiController(IDeliveryPricing pricing) => _pricing = pricing;

    /// <summary>Every governorate with its price, in the order they are configured.</summary>
    [HttpGet("governorates")]
    [ProducesResponseType(typeof(List<GovernoratePriceDto>), StatusCodes.Status200OK)]
    public ActionResult<List<GovernoratePriceDto>> Governorates() =>
        _pricing.Governorates
            .Select(name => new GovernoratePriceDto
            {
                Governorate = name,
                Price = _pricing.PriceFor(name) ?? 0m
            })
            .ToList();
}
