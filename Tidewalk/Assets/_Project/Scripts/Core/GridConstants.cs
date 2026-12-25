using System;

namespace Tidewalk.Core
{
    /// <summary>
    /// Shared numeric constants for Tidewalk's grid rules.
    /// </summary>
    public static class GridConstants
    {
        public const int MinWaterLevel = 0;
        public const int MaxWaterLevel = 3;

        /// <summary>
        /// Stone/Start/Goal heights range from 1..4.
        /// A tile with height h is walkable iff h > waterLevel, so h = 4 never floods.
        /// </summary>
        public const int MinTileHeight = 1;
        public const int MaxTileHeight = 4;

        /// <summary>
        /// Default height for Start and Goal tiles (dry at every water level).
        /// </summary>
        public const int DefaultAnchorHeight = 4;

        /// <summary>
        /// Maximum vertical difference allowed when stepping between adjacent walkable cells.
        /// 0 = strictly flush walking only; every elevation change requires riding a Raft.
        /// </summary>
        public const int MaxStepHeightDiff = 0;

        /// <summary>
        /// Maximum supported grid dimension (3x3 to 8x8 standard; allows future expansion).
        /// </summary>
        public const int MaxGridDimension = 8;

        /// <summary>
        /// Maximum total cells supported in bitmask state snapshots (8x8 = 64).
        /// </summary>
        public const int MaxBitmaskCells = 64;
    }
}
