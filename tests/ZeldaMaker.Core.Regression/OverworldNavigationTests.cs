using ZeldaMaker.Core;

internal static class OverworldNavigationTests
{
    public static void Run(Action<string,bool> check)
    {
        check("workspace-adjacent-rooms",
            OverworldNavigation.TryAdjacent(0xA2,CardinalDirection.North,out int north)&&north==0x92&&
            OverworldNavigation.TryAdjacent(0xA2,CardinalDirection.South,out int south)&&south==0xB2&&
            OverworldNavigation.TryAdjacent(0xA2,CardinalDirection.East,out int east)&&east==0xA3&&
            OverworldNavigation.TryAdjacent(0xA2,CardinalDirection.West,out int west)&&west==0xA1&&
            !OverworldNavigation.TryAdjacent(0xAF,CardinalDirection.East,out int blocked)&&blocked==0xAF&&
            !OverworldNavigation.TryAdjacent(0,CardinalDirection.North,out _)&&
            !OverworldNavigation.TryAdjacent(0xFF,CardinalDirection.South,out _));
        var cell=new Cell(9,7);
        check("workspace-cell-navigation",
            OverworldNavigation.TryMoveCell(cell,CardinalDirection.West,out var left)&&left==new Cell(8,7)&&
            OverworldNavigation.TryMoveCell(cell,CardinalDirection.North,out var up)&&up==new Cell(9,6)&&
            !OverworldNavigation.TryMoveCell(cell,CardinalDirection.East,out var same)&&same==cell&&
            !OverworldNavigation.TryMoveCell(cell,CardinalDirection.South,out _)&&
            !OverworldNavigation.TryMoveCell(new Cell(0,0),CardinalDirection.North,out _));
    }
}
