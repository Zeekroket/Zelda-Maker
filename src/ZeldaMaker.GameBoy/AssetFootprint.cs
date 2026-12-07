using ZeldaMaker.Core;

namespace ZeldaMaker.GameBoy;

public sealed record FootprintCell(int X,int Y);

// Graphic footprint only. Geometry does not establish collision, native
// ownership, progression dependencies or placement validity.
public static class AssetFootprint
{
    public static IReadOnlyList<FootprintCell> Cells(OverworldAssetDefinition asset)
    {
        ArgumentNullException.ThrowIfNull(asset);
        if(asset.Macro is not null)
            return asset.Macro.Cells.Select(c=>new FootprintCell(c.X,c.Y)).ToList().AsReadOnly();
        if(asset.Kind==OverworldAssetKind.OverlayTile ||
            asset.MatchingOverlayContexts is {Count:>0})
            return Array.AsReadOnly(new[]{new FootprintCell(0,0)});
        return Array.Empty<FootprintCell>();
    }

    public static bool Fits(IReadOnlyList<FootprintCell> cells,Cell anchor)
    {
        ArgumentNullException.ThrowIfNull(cells);
        ArgumentNullException.ThrowIfNull(anchor);
        return cells.Count>0 && cells.All(c=>
            (long)anchor.X+c.X>=0 && (long)anchor.X+c.X<10 &&
            (long)anchor.Y+c.Y>=0 && (long)anchor.Y+c.Y<8);
    }
}
