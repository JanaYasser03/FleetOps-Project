using FleetOps.Models;

namespace FleetOps.Services.Fleet;

public interface IFuelService
{
    Task<List<FuelRecord>> GetAllAsync(string? search);
    Task<FuelRecord?> GetByIdAsync(int id);
    Task CreateAsync(FuelRecord record);
    Task UpdateAsync(FuelRecord record);
    Task DeleteAsync(int id);
}