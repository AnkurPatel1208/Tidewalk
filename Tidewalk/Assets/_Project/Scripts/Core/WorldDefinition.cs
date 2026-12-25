using System;

namespace Tidewalk.Core
{
    /// <summary>
    /// Extensible configuration for a single Tidewalk world (palette, mechanics, sizing, difficulty).
    /// Add more WorldDefinitions to grow beyond 10 worlds / 200 levels without code changes.
    /// </summary>
    [Serializable]
    public class WorldDefinition
    {
        public int worldIndex;
        public string worldId;
        public string displayName;
        public string paletteId;
        public int levelCount = 20;

        public MechanicFlags primaryMechanic;
        public MechanicFlags enabledMechanics;

        public int minWidth = 4;
        public int maxWidth = 6;
        public int minHeight = 4;
        public int maxHeight = 6;

        public int minWaterAllowed = 0;
        public int maxWaterAllowed = 3;

        public int minRafts = 1;
        public int maxRafts = 3;

        public int minParThreshold = 4;
        public int breatherParMin = 4;
        public int breatherParMax = 7;
        public int minWaterChangesRequired = 1;

        public static WorldDefinition[] CreateDefaultCampaign()
        {
            return new[]
            {
                new WorldDefinition
                {
                    worldIndex = 0, worldId = "w01", displayName = "Still Pool",
                    paletteId = "dusk_lilac", levelCount = 20,
                    primaryMechanic = MechanicFlags.None,
                    enabledMechanics = MechanicFlags.None,
                    minWidth = 4, maxWidth = 5, minHeight = 4, maxHeight = 5,
                    minWaterAllowed = 0, maxWaterAllowed = 3,
                    minRafts = 1, maxRafts = 2,
                    minParThreshold = 4, breatherParMin = 3, breatherParMax = 6,
                    minWaterChangesRequired = 1
                },
                new WorldDefinition
                {
                    worldIndex = 1, worldId = "w02", displayName = "Dusk Cistern",
                    paletteId = "sunrise_coral", levelCount = 20,
                    primaryMechanic = MechanicFlags.LockedWaterRange,
                    enabledMechanics = MechanicFlags.LockedWaterRange,
                    minWidth = 4, maxWidth = 5, minHeight = 4, maxHeight = 5,
                    minWaterAllowed = 0, maxWaterAllowed = 3,
                    minRafts = 1, maxRafts = 3,
                    minParThreshold = 5, breatherParMin = 4, breatherParMax = 7,
                    minWaterChangesRequired = 1
                },
                new WorldDefinition
                {
                    worldIndex = 2, worldId = "w03", displayName = "Sunrise Steps",
                    paletteId = "mint_lagoon", levelCount = 20,
                    primaryMechanic = MechanicFlags.OneWayTiles,
                    enabledMechanics = MechanicFlags.OneWayTiles,
                    minWidth = 4, maxWidth = 6, minHeight = 4, maxHeight = 6,
                    minRafts = 1, maxRafts = 3,
                    minParThreshold = 5, breatherParMin = 4, breatherParMax = 7,
                    minWaterChangesRequired = 1
                },
                new WorldDefinition
                {
                    worldIndex = 3, worldId = "w04", displayName = "Driftwood Canal",
                    paletteId = "golden_hour", levelCount = 20,
                    primaryMechanic = MechanicFlags.MovingRaftRails,
                    enabledMechanics = MechanicFlags.MovingRaftRails,
                    minWidth = 5, maxWidth = 6, minHeight = 4, maxHeight = 6,
                    minRafts = 0, maxRafts = 2,
                    minParThreshold = 5, breatherParMin = 4, breatherParMax = 7,
                    minWaterChangesRequired = 1
                },
                new WorldDefinition
                {
                    worldIndex = 4, worldId = "w05", displayName = "Lantern Locks",
                    paletteId = "amber_lantern", levelCount = 20,
                    primaryMechanic = MechanicFlags.SwitchGates,
                    enabledMechanics = MechanicFlags.SwitchGates,
                    minWidth = 5, maxWidth = 6, minHeight = 5, maxHeight = 6,
                    minRafts = 1, maxRafts = 2,
                    minParThreshold = 6, breatherParMin = 5, breatherParMax = 8,
                    minWaterChangesRequired = 1
                },
                new WorldDefinition
                {
                    worldIndex = 5, worldId = "w06", displayName = "Twin Tides",
                    paletteId = "rose_quartz", levelCount = 20,
                    primaryMechanic = MechanicFlags.LinkedRaftPairs,
                    enabledMechanics = MechanicFlags.LinkedRaftPairs,
                    minWidth = 5, maxWidth = 7, minHeight = 5, maxHeight = 6,
                    minRafts = 2, maxRafts = 4,
                    minParThreshold = 6, breatherParMin = 5, breatherParMax = 8,
                    minWaterChangesRequired = 1
                },
                new WorldDefinition
                {
                    worldIndex = 6, worldId = "w07", displayName = "Saltglass Walk",
                    paletteId = "seafoam_mist", levelCount = 20,
                    primaryMechanic = MechanicFlags.FragileTiles,
                    enabledMechanics = MechanicFlags.FragileTiles,
                    minWidth = 5, maxWidth = 7, minHeight = 5, maxHeight = 7,
                    minRafts = 1, maxRafts = 3,
                    minParThreshold = 6, breatherParMin = 5, breatherParMax = 8,
                    minWaterChangesRequired = 1
                },
                new WorldDefinition
                {
                    worldIndex = 7, worldId = "w08", displayName = "Moonpull Basin",
                    paletteId = "midnight_indigo", levelCount = 20,
                    primaryMechanic = MechanicFlags.TideSteps,
                    enabledMechanics = MechanicFlags.TideSteps,
                    minWidth = 5, maxWidth = 7, minHeight = 5, maxHeight = 7,
                    minRafts = 1, maxRafts = 3,
                    minParThreshold = 6, breatherParMin = 5, breatherParMax = 8,
                    minWaterChangesRequired = 0
                },
                new WorldDefinition
                {
                    worldIndex = 8, worldId = "w09", displayName = "Clockwork Spire",
                    paletteId = "terracotta_dusk", levelCount = 20,
                    primaryMechanic = MechanicFlags.RotatingStairs,
                    enabledMechanics = MechanicFlags.RotatingStairs,
                    minWidth = 5, maxWidth = 7, minHeight = 5, maxHeight = 7,
                    minRafts = 1, maxRafts = 3,
                    minParThreshold = 6, breatherParMin = 5, breatherParMax = 8,
                    minWaterChangesRequired = 1
                },
                new WorldDefinition
                {
                    worldIndex = 9, worldId = "w10", displayName = "Sanctuary",
                    paletteId = "aurora_pearl", levelCount = 20,
                    primaryMechanic = MechanicFlags.None,
                    enabledMechanics = MechanicFlags.LockedWaterRange
                                       | MechanicFlags.OneWayTiles
                                       | MechanicFlags.SwitchGates
                                       | MechanicFlags.LinkedRaftPairs
                                       | MechanicFlags.FragileTiles
                                       | MechanicFlags.RotatingStairs,
                    minWidth = 6, maxWidth = 8, minHeight = 6, maxHeight = 8,
                    minRafts = 2, maxRafts = 4,
                    minParThreshold = 7, breatherParMin = 5, breatherParMax = 9,
                    minWaterChangesRequired = 1
                }
            };
        }
    }

    /// <summary>
    /// Manifest saved alongside level JSONs so runtime LevelLoader and Level Select
    /// dynamically load any number of worlds and levels.
    /// </summary>
    [Serializable]
    public class CampaignManifest
    {
        public int version = 1;
        public int totalLevels;
        public WorldManifestEntry[] worlds = Array.Empty<WorldManifestEntry>();
    }

    [Serializable]
    public class WorldManifestEntry
    {
        public int worldIndex;
        public string worldId;
        public string displayName;
        public string paletteId;
        public MechanicFlags primaryMechanic;
        public string[] levelIds = Array.Empty<string>();
        public int[] parMoves = Array.Empty<int>();
    }
}
