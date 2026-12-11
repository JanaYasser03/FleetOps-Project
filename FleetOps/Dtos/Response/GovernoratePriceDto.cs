namespace FleetOps.Dtos.Response;

/// <summary>One governorate and the flat price of a delivery to it.</summary>
public class GovernoratePriceDto
{
    public string Governorate { get; set; } = string.Empty;
    public decimal Price { get; set; }
}
