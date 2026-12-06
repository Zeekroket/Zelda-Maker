using System.Collections.ObjectModel;

namespace ZeldaMaker.Core;

// Logical placement only. Native footprints, layers, collision and bindings
// are deliberately not inferred from an anchor or asset ID.
public sealed record Placement
{
    public PlacementId Id { get; }
    public AssetId Asset { get; }
    public RoomId Room { get; }
    public Cell Anchor { get; }

    public Placement(PlacementId id, AssetId asset, RoomId room, Cell anchor)
    {
        Id = id ?? throw new ArgumentNullException(nameof(id));
        Asset = asset ?? throw new ArgumentNullException(nameof(asset));
        Room = room ?? throw new ArgumentNullException(nameof(room));
        Anchor = anchor ?? throw new ArgumentNullException(nameof(anchor));
    }
}

public sealed class ProjectState
{
    public ProjectId Id { get; }
    public IReadOnlyDictionary<PlacementId, Placement> Placements { get; }

    public ProjectState(ProjectId id, IEnumerable<Placement>? placements = null)
    {
        Id = id ?? throw new ArgumentNullException(nameof(id));
        var owned = new Dictionary<PlacementId, Placement>();
        foreach (var placement in placements ?? [])
        {
            ArgumentNullException.ThrowIfNull(placement);
            owned.Add(placement.Id, placement);
        }
        Placements = new ReadOnlyDictionary<PlacementId, Placement>(owned);
    }
}
