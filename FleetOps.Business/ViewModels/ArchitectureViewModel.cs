namespace FleetOps.ViewModels;

/// <summary>Everything the Architecture page shows, built from the running application.</summary>
public class ArchitectureViewModel
{
    public int MvcControllerCount { get; set; }
    public int ApiControllerCount { get; set; }
    public int ApiEndpointCount { get; set; }
    public int ServiceCount { get; set; }
    public int EntityCount { get; set; }

    public List<LayerRow> Layers { get; set; } = new();
    public List<FlowStep> Flow { get; set; } = new();
    public List<AccountRow> Accounts { get; set; } = new();
    public List<ServiceRow> Services { get; set; } = new();
    public List<ApiRow> Apis { get; set; } = new();
    public List<EntityRow> Entities { get; set; } = new();
}

public record LayerRow(string Layer, string Folder, string Contents);

public record FlowStep(int Number, string Title, string Detail);

public record AccountRow(string AccountType, string Roles, string LandsOn, string Notes);

public record ServiceRow(string Contract, string Implementation, string UsedBy);

public record ApiRow(string Controller, string Route, int Endpoints);

public record EntityRow(string Entity, string Table, int Properties, int Relationships);
