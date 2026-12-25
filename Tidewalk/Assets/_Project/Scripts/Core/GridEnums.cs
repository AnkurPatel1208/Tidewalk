using System;

namespace Tidewalk.Core
{
    /// <summary>
    /// Core cell types for a Tidewalk level grid.
    /// </summary>
    public enum CellType
    {
        Empty = 0,
        Stone = 1,
        Pillar = 2,
        Raft = 3,
        Start = 4,
        Goal = 5
    }

    /// <summary>
    /// Cardinal directions on the grid (Y+ is North / up-right in isometric view).
    /// </summary>
    public enum Direction
    {
        None = 0,
        North = 1,
        East = 2,
        South = 3,
        West = 4
    }

    /// <summary>
    /// Bitmask flags for optional world mechanics introduced across Worlds 2..10.
    /// </summary>
    [Flags]
    public enum MechanicFlags
    {
        None = 0,
        LockedWaterRange = 1 << 0,
        OneWayTiles = 1 << 1,
        MovingRaftRails = 1 << 2,
        SwitchGates = 1 << 3,
        LinkedRaftPairs = 1 << 4,
        FragileTiles = 1 << 5,
        TideSteps = 1 << 6,
        RotatingStairs = 1 << 7
    }

    /// <summary>
    /// Helper utilities for cardinal directions.
    /// </summary>
    public static class DirectionUtility
    {
        public static readonly Direction[] Cardinals =
        {
            Direction.North,
            Direction.East,
            Direction.South,
            Direction.West
        };

        public static GridCoord ToOffset(Direction dir)
        {
            switch (dir)
            {
                case Direction.North: return new GridCoord(0, 1);
                case Direction.East: return new GridCoord(1, 0);
                case Direction.South: return new GridCoord(0, -1);
                case Direction.West: return new GridCoord(-1, 0);
                default: return GridCoord.Zero;
            }
        }

        public static Direction FromDelta(int dx, int dy)
        {
            if (dx == 0 && dy == 1) return Direction.North;
            if (dx == 1 && dy == 0) return Direction.East;
            if (dx == 0 && dy == -1) return Direction.South;
            if (dx == -1 && dy == 0) return Direction.West;
            return Direction.None;
        }

        public static Direction Opposite(Direction dir)
        {
            switch (dir)
            {
                case Direction.North: return Direction.South;
                case Direction.East: return Direction.West;
                case Direction.South: return Direction.North;
                case Direction.West: return Direction.East;
                default: return Direction.None;
            }
        }

        public static Direction RotateClockwise(Direction dir)
        {
            switch (dir)
            {
                case Direction.North: return Direction.East;
                case Direction.East: return Direction.South;
                case Direction.South: return Direction.West;
                case Direction.West: return Direction.North;
                default: return Direction.None;
            }
        }
    }
}
