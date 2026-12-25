using System;

namespace Tidewalk.Core
{
    /// <summary>
    /// Serializable blueprint for a single grid cell.
    /// Core fields are used in Phase 1+; mechanic fields default to inert values
    /// until their corresponding world mechanic is enabled in Phase 7.
    /// </summary>
    [Serializable]
    public struct CellData
    {
        public CellType type;

        /// <summary>
        /// Elevation height in range [1..4] for Stone, Pillar, Start, and Goal cells.
        /// Unused for Empty and standard Raft cells (raft height is derived from water level).
        /// </summary>
        public int height;

        // --- Optional mechanic metadata (Worlds 3..10) ---

        /// <summary>
        /// If not None (and OneWayTiles enabled), player may only exit/enter along this direction.
        /// </summary>
        public Direction oneWayDir;

        /// <summary>
        /// If true on a Raft (and LinkedRaftPairs enabled), raft rises opposite to water:
        /// topHeight = (MaxWaterLevel - waterLevel) + 1.
        /// </summary>
        public bool isInvertedRaft;

        /// <summary>
        /// If true (and FragileTiles enabled), tile breaks after the player leaves it.
        /// </summary>
        public bool isFragile;

        /// <summary>
        /// Non-negative switch/gate group ID when this cell is a switch or gate (otherwise -1).
        /// </summary>
        public int groupId;

        /// <summary>
        /// True when this cell acts as a switch that toggles all gates sharing groupId.
        /// </summary>
        public bool isSwitch;

        /// <summary>
        /// True when this cell is a toggleable gate sharing groupId.
        /// </summary>
        public bool isGate;

        /// <summary>
        /// Initial open state for gate cells.
        /// </summary>
        public bool gateStartsOpen;

        /// <summary>
        /// True when this cell is a rotatable bridge/stair tile (Phase 7).
        /// When rotated, passable axis flips 90 degrees (North-South <-> East-West).
        /// </summary>
        public bool isRotatingStair;

        /// <summary>
        /// Initial passable axis for rotating stairs: false = North/South, true = East/West.
        /// </summary>
        public bool stairStartsEastWest;

        public static CellData Empty() => new CellData
        {
            type = CellType.Empty,
            height = 0,
            oneWayDir = Direction.None,
            groupId = -1
        };

        public static CellData Stone(int height) => new CellData
        {
            type = CellType.Stone,
            height = height,
            oneWayDir = Direction.None,
            groupId = -1
        };

        public static CellData Pillar(int height = GridConstants.DefaultAnchorHeight) => new CellData
        {
            type = CellType.Pillar,
            height = height,
            oneWayDir = Direction.None,
            groupId = -1
        };

        public static CellData Raft(bool isInverted = false) => new CellData
        {
            type = CellType.Raft,
            height = 1,
            oneWayDir = Direction.None,
            isInvertedRaft = isInverted,
            groupId = -1
        };

        public static CellData Start(int height = GridConstants.DefaultAnchorHeight) => new CellData
        {
            type = CellType.Start,
            height = height,
            oneWayDir = Direction.None,
            groupId = -1
        };

        public static CellData Goal(int height = GridConstants.DefaultAnchorHeight) => new CellData
        {
            type = CellType.Goal,
            height = height,
            oneWayDir = Direction.None,
            groupId = -1
        };
    }

    /// <summary>
    /// Definition for a moving raft operating along a linear track of grid cells.
    /// Used by World 4+ (MovingRaftRails).
    /// </summary>
    [Serializable]
    public struct RailDef
    {
        public int railId;
        public GridCoord[] stops;
        public int startStopIndex;
    }
}
