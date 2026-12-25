using System;

namespace Tidewalk.Core
{
    /// <summary>
    /// Serializable level definition used for JSON export/import and ScriptableObject overrides.
    /// Flat row-major cell layout: index = y * width + x.
    /// </summary>
    [Serializable]
    public class LevelData
    {
        public string levelId = "w01_l01";
        public int worldIndex = 0;
        public int levelInWorld = 0;
        public string displayName = "";

        public int width = 3;
        public int height = 3;

        public int minWater = GridConstants.MinWaterLevel;
        public int maxWater = GridConstants.MaxWaterLevel;
        public int startWater = 0;

        /// <summary>
        /// Solver-measured minimum number of actions (moves/water steps) to reach Goal.
        /// Used for 1-3 star thresholds and difficulty curve sorting.
        /// </summary>
        public int parMoves = 0;

        public bool isTutorial = false;
        public string tutorialHintKey = "";

        /// <summary>
        /// Bitmask of optional mechanics active in this level.
        /// </summary>
        public MechanicFlags mechanics = MechanicFlags.None;

        /// <summary>
        /// For TideSteps mechanic: auto-shifts water every N player moves (0 = disabled).
        /// </summary>
        public int tideStepInterval = 0;

        /// <summary>
        /// Initial tide direction when TideSteps is enabled (true = rising, false = falling).
        /// </summary>
        public bool tideStartsRising = true;

        /// <summary>
        /// Row-major cell array of length width * height.
        /// </summary>
        public CellData[] cells = Array.Empty<CellData>();

        /// <summary>
        /// Optional moving raft rail definitions.
        /// </summary>
        public RailDef[] rails = Array.Empty<RailDef>();

        public static LevelData CreateEmpty(int width, int height, string levelId = "custom")
        {
            if (width <= 0 || height <= 0)
                throw new ArgumentOutOfRangeException(nameof(width), "Grid dimensions must be positive.");

            CellData[] cells = new CellData[width * height];
            for (int i = 0; i < cells.Length; i++)
                cells[i] = CellData.Empty();

            return new LevelData
            {
                levelId = levelId,
                width = width,
                height = height,
                minWater = GridConstants.MinWaterLevel,
                maxWater = GridConstants.MaxWaterLevel,
                startWater = GridConstants.MinWaterLevel,
                cells = cells,
                rails = Array.Empty<RailDef>()
            };
        }

        public bool InBounds(int x, int y) => x >= 0 && x < width && y >= 0 && y < height;

        public bool InBounds(GridCoord coord) => InBounds(coord.x, coord.y);

        public int ToIndex(int x, int y) => y * width + x;

        public CellData GetCell(int x, int y) => cells[y * width + x];

        public CellData GetCell(GridCoord coord) => cells[coord.y * width + coord.x];

        public void SetCell(int x, int y, CellData cell) => cells[y * width + x] = cell;

        public void SetCell(GridCoord coord, CellData cell) => cells[coord.y * width + coord.x] = cell;
    }
}
