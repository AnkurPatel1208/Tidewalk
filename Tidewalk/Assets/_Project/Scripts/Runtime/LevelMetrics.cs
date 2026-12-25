using Tidewalk.Core;
using UnityEngine;

namespace Tidewalk.Runtime
{
    /// <summary>
    /// Single source of truth converting Tidewalk integer grid coordinates & heights
    /// into world-space positions for tiles, water, rafts, camera, and player.
    /// </summary>
    public static class LevelMetrics
    {
        public const float TileSize = 1.0f;
        public const float HeightUnit = 0.62f;

        /// <summary>
        /// Offset placing water surface slightly above h=w so flooded stones visibly submerge
        /// beneath translucent water while staying shallow enough for caustics to shimmer.
        /// </summary>
        public const float WaterSurfaceOffset = 0.14f;

        /// <summary>
        /// Solid foundation depth below y = 0 so tall basins always show grounded stone beneath water.
        /// </summary>
        public const float StoneBaseY = -1.6f;

        /// <summary>
        /// Thickness of the floating wooden raft hull below its top walking surface.
        /// </summary>
        public const float RaftThickness = 0.24f;

        /// <summary>
        /// Shader property ID for global water height used by Tidewalk/Stone caustics and wet darkening.
        /// </summary>
        public static readonly int GlobalWaterHeightId = Shader.PropertyToID("_TidewalkWaterHeight");

        public static Vector3 GridOriginOffset(int width, int height)
        {
            return new Vector3(-(width - 1) * 0.5f * TileSize, 0f, -(height - 1) * 0.5f * TileSize);
        }

        public static Vector3 GridToWorldXZ(GridCoord coord, int width, int height)
        {
            Vector3 origin = GridOriginOffset(width, height);
            return new Vector3(origin.x + coord.x * TileSize, 0f, origin.z + coord.y * TileSize);
        }

        public static float GetSurfaceY(int integerHeight)
        {
            return integerHeight * HeightUnit;
        }

        public static float GetWaterSurfaceY(int waterLevel)
        {
            return waterLevel * HeightUnit + WaterSurfaceOffset;
        }

        public static Vector3 GetCellTopWorldPos(GridCoord coord, int integerHeight, int width, int height)
        {
            Vector3 p = GridToWorldXZ(coord, width, height);
            p.y = GetSurfaceY(integerHeight);
            return p;
        }

        public static Bounds ComputeLevelBounds(int width, int height)
        {
            Vector3 center = new Vector3(0f, HeightUnit * 2.0f, 0f);
            Vector3 size = new Vector3(width * TileSize + 1.2f, HeightUnit * 5.0f, height * TileSize + 1.2f);
            return new Bounds(center, size);
        }
    }
}
