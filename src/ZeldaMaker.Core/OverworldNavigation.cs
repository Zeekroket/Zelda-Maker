namespace ZeldaMaker.Core;

// Navigation is independent of native graphics and project edit history.
public enum CardinalDirection { North, South, West, East }

public static class OverworldNavigation
{
    private static (int X,int Y) Delta(CardinalDirection direction) => direction switch
    {
        CardinalDirection.North => (0,-1),
        CardinalDirection.South => (0,1),
        CardinalDirection.West => (-1,0),
        CardinalDirection.East => (1,0),
        _ => throw new ArgumentOutOfRangeException(nameof(direction))
    };

    public static bool TryAdjacent(int slot, CardinalDirection direction, out int adjacent)
    {
        if ((uint)slot >= 256) throw new ArgumentOutOfRangeException(nameof(slot));
        var (dx,dy)=Delta(direction);
        int x=(slot&15)+dx, y=(slot>>4)+dy;
        adjacent=slot;
        if ((uint)x>=16 || (uint)y>=16) return false;
        adjacent=y*16+x;
        return true;
    }

    public static bool TryMoveCell(Cell cell, CardinalDirection direction, out Cell next)
    {
        ArgumentNullException.ThrowIfNull(cell);
        if (cell.X>=10 || cell.Y>=8) throw new ArgumentOutOfRangeException(nameof(cell));
        var (dx,dy)=Delta(direction);
        int x=cell.X+dx,y=cell.Y+dy;
        next=cell;
        if ((uint)x>=10 || (uint)y>=8) return false;
        next=new(x,y);
        return true;
    }
}
