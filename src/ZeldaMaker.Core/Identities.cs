namespace ZeldaMaker.Core;

public sealed record ProjectId
{
    public Guid Value { get; }
    public ProjectId(Guid value) => Value = value != Guid.Empty
        ? value : throw new ArgumentException("Project identity must not be empty.", nameof(value));
}

public sealed record PlacementId
{
    public Guid Value { get; }
    public PlacementId(Guid value) => Value = value != Guid.Empty
        ? value : throw new ArgumentException("Placement identity must not be empty.", nameof(value));
}

public sealed record AssetId
{
    public string Value { get; }
    public AssetId(string value) => Value = !string.IsNullOrWhiteSpace(value)
        ? value : throw new ArgumentException("Asset identity must not be blank.", nameof(value));
}

public sealed record RoomId
{
    public string Map { get; }
    public int Room { get; }
    public string Variant { get; }

    public RoomId(string map, int room, string variant)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(map);
        ArgumentException.ThrowIfNullOrWhiteSpace(variant);
        ArgumentOutOfRangeException.ThrowIfNegative(room);
        Map = map;
        Room = room;
        Variant = variant;
    }
}

public sealed record Cell
{
    public int X { get; }
    public int Y { get; }
    public Cell(int x, int y)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(x);
        ArgumentOutOfRangeException.ThrowIfNegative(y);
        X = x;
        Y = y;
    }
}
