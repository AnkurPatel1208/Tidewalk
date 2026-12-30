using System;
using System.Collections.Generic;
using System.Text;

namespace Tidewalk.Core
{
    /// <summary>
    /// Parameters controlling random architectural level generation and solver filtering.
    /// </summary>
    [Serializable]
    public class GeneratorParams
    {
        public int width = 5;
        public int height = 5;
        public int minWater = 0;
        public int maxWater = 3;
        public int minRafts = 1;
        public int maxRafts = 3;
        public MechanicFlags enabledMechanics = MechanicFlags.None;
        public MechanicFlags requiredMechanic = MechanicFlags.None;
        public int minParMoves = 5;
        public int maxParMoves = 28;
        public int minWaterChanges = 1;
        public int minDistinctCells = 4;
        public bool rejectWalkOnly = true;
        public int maxSolverStates = 12000;
        public int maxAttempts = 250;
        public int seed = 1337;
    }

    public sealed class GeneratedLevelEntry
    {
        public LevelData Level;
        public SolveResult Solve;
        public string LayoutSignature;
        public bool IsBreather;
    }

    /// <summary>
    /// Seeded constructive level generator paired with exact BFS solver validation.
    /// Produces floating-temple layouts (paths, height plateaus, rafts, framing pillars),
    /// rejects trivial/unsolvable/walk-only candidates, and sorts each world easy -> hard
    /// with relaxing breather levels every 5th slot.
    /// </summary>
    public static class LevelGenerator
    {
        private static readonly string[] RoomSuffixes =
        {
            "Court", "Terrace", "Basin", "Causeway", "Gate",
            "Walk", "Steps", "Bridge", "Mirror", "Arch",
            "Well", "Alcove", "Spire", "Passage", "Cistern",
            "Drift", "Sanctum", "Landing", "Chamber", "Overlook"
        };

        public static GeneratedLevelEntry GenerateSingle(GeneratorParams p, Random rng, string levelId = "gen")
        {
            if (p == null) throw new ArgumentNullException(nameof(p));
            rng = rng ?? new Random(p.seed);

            for (int attempt = 0; attempt < p.maxAttempts; attempt++)
            {
                LevelData candidate = BuildCandidate(p, rng, levelId);
                if (candidate == null || !GridModel.Validate(candidate, out _))
                    continue;

                SolveResult solve = LevelSolver.Solve(candidate, p.maxSolverStates, checkWalkOnly: p.rejectWalkOnly);
                if (!solve.Solvable || solve.HitStateLimit)
                    continue;

                if (solve.MinActions < p.minParMoves || solve.MinActions > p.maxParMoves)
                    continue;

                if (solve.WaterChanges < p.minWaterChanges)
                    continue;

                if (p.rejectWalkOnly && solve.WalkOnlySolvable)
                    continue;

                if (solve.DistinctCellsVisited < p.minDistinctCells)
                    continue;

                if (!MatchesRequiredMechanic(p.requiredMechanic, candidate, solve))
                    continue;

                // Guarantee every tile, raft, switch, gate, stair, rail stop, Start, Goal,
                // and solution path step is clearly visible & clickable from the fixed isometric camera.
                if (!IsometricVisibility.CheckLevel(candidate, solve, out _, rejectDenseBricks: true, checkAllStonesAtRest: true))
                    continue;

                candidate.parMoves = solve.MinActions;
                return new GeneratedLevelEntry
                {
                    Level = candidate,
                    Solve = solve,
                    LayoutSignature = ComputeSignature(candidate)
                };
            }

            return null;
        }

        public static List<GeneratedLevelEntry> GenerateWorld(
            WorldDefinition world,
            int baseSeed,
            LevelData[] overridesForWorld = null,
            int maxAttemptsPerSlot = 350,
            Action<string> progressLog = null)
        {
            var rng = new Random(baseSeed + world.worldIndex * 7919);
            int totalSlots = world.levelCount;
            var result = new GeneratedLevelEntry[totalSlots];
            var usedSignatures = new HashSet<string>();

            // 1. Lock in any handcrafted overrides (e.g. Tutorials 1..10 in World 1).
            if (overridesForWorld != null)
            {
                for (int i = 0; i < overridesForWorld.Length; i++)
                {
                    LevelData ov = overridesForWorld[i];
                    if (ov == null || ov.worldIndex != world.worldIndex)
                        continue;

                    int slot = ov.levelInWorld;
                    if (slot < 0 || slot >= totalSlots)
                        continue;

                    SolveResult solve = LevelSolver.Solve(ov, maxStates: 40000, checkWalkOnly: true);
                    if (!solve.Solvable)
                        throw new InvalidOperationException($"Override {ov.levelId} is unsolvable!");

                    ov.parMoves = solve.MinActions;
                    string sig = ComputeSignature(ov);
                    usedSignatures.Add(sig);
                    result[slot] = new GeneratedLevelEntry
                    {
                        Level = ov,
                        Solve = solve,
                        LayoutSignature = sig,
                        IsBreather = ((slot + 1) % 5 == 0)
                    };
                }
            }

            // Identify remaining slots split into normal and breather (every 5th level: 5, 10, 15, 20).
            var normalSlots = new List<int>();
            var breatherSlots = new List<int>();
            for (int i = 0; i < totalSlots; i++)
            {
                if (result[i] != null) continue;
                if ((i + 1) % 5 == 0)
                    breatherSlots.Add(i);
                else
                    normalSlots.Add(i);
            }

            // 2. Generate breather levels (gentle, shorter par, relaxing).
            var breathers = new List<GeneratedLevelEntry>(breatherSlots.Count);
            int breatherGuard = 0;
            while (breathers.Count < breatherSlots.Count && breatherGuard < breatherSlots.Count * 12)
            {
                breatherGuard++;
                GeneratorParams bp = CreateParamsForWorld(world, rng, isBreather: true, maxAttemptsPerSlot);
                GeneratedLevelEntry entry = GenerateSingle(bp, rng, $"{world.worldId}_b{breathers.Count}");
                if (entry == null)
                {
                    // Gentle fallback relaxing the required mechanic if tight breather constraints stall.
                    bp.requiredMechanic = MechanicFlags.None;
                    bp.minParMoves = Math.Max(3, world.breatherParMin - 1);
                    bp.maxParMoves = world.breatherParMax + 4;
                    bp.minWaterChanges = world.minWaterChangesRequired > 0 ? 1 : 0;
                    bp.rejectWalkOnly = world.minWaterChangesRequired > 0;
                    entry = GenerateSingle(bp, rng, $"{world.worldId}_b{breathers.Count}");
                }

                if (entry == null || !usedSignatures.Add(entry.LayoutSignature))
                    continue;

                entry.IsBreather = true;
                breathers.Add(entry);
            }

            breathers.Sort((a, b) => a.Solve.DifficultyScore.CompareTo(b.Solve.DifficultyScore));
            for (int i = 0; i < breatherSlots.Count && i < breathers.Count; i++)
                result[breatherSlots[i]] = breathers[i];

            // 3. Generate normal levels with a slight surplus so sorting gives a smooth easy -> hard ramp.
            int desiredNormals = normalSlots.Count;
            int poolTarget = desiredNormals + Math.Min(6, desiredNormals / 2);
            var normalPool = new List<GeneratedLevelEntry>(poolTarget);
            int guard = 0;

            while (normalPool.Count < poolTarget && guard < poolTarget * 10)
            {
                guard++;
                GeneratorParams np = CreateParamsForWorld(world, rng, isBreather: false, maxAttemptsPerSlot);
                GeneratedLevelEntry entry = GenerateSingle(np, rng, $"{world.worldId}_n{normalPool.Count}");

                if (entry == null && guard > desiredNormals * 3)
                {
                    // Gradually relax par bounds slightly if world rules are exceptionally strict,
                    // while ALWAYS guaranteeing solvability and non-walk-only core puzzle quality.
                    np.minParMoves = Math.Max(4, world.minParThreshold - 1);
                    np.maxParMoves = 34;
                    if (guard > desiredNormals * 6)
                        np.requiredMechanic = MechanicFlags.None;
                    entry = GenerateSingle(np, rng, $"{world.worldId}_n{normalPool.Count}");
                }

                if (entry == null || !usedSignatures.Add(entry.LayoutSignature))
                    continue;

                normalPool.Add(entry);
            }

            if (normalPool.Count < desiredNormals)
            {
                progressLog?.Invoke($"[LevelGenerator] World {world.worldId}: generated {normalPool.Count}/{desiredNormals} strict levels; filling remaining with core-validated puzzles.");
                int safety = 0;
                while (normalPool.Count < desiredNormals && safety < 200)
                {
                    safety++;
                    GeneratorParams fallback = CreateParamsForWorld(world, rng, isBreather: false, maxAttempts: 500);
                    fallback.requiredMechanic = MechanicFlags.None;
                    fallback.minParMoves = Math.Max(4, world.minParThreshold - 1);
                    fallback.maxParMoves = 36;
                    fallback.minWaterChanges = world.minWaterChangesRequired > 0 ? 1 : 0;
                    fallback.rejectWalkOnly = world.minWaterChangesRequired > 0;
                    fallback.minDistinctCells = 3;
                    GeneratedLevelEntry entry = GenerateSingle(fallback, rng, $"{world.worldId}_fb{normalPool.Count}");
                    if (entry != null && (usedSignatures.Add(entry.LayoutSignature) || safety > 60))
                        normalPool.Add(entry);
                }
            }

            // Pick desiredNormals evenly spanning the difficulty range, then sort easy -> hard.
            normalPool.Sort((a, b) => a.Solve.DifficultyScore.CompareTo(b.Solve.DifficultyScore));
            var chosen = new List<GeneratedLevelEntry>(desiredNormals);
            if (normalPool.Count == desiredNormals)
            {
                chosen.AddRange(normalPool);
            }
            else
            {
                for (int i = 0; i < desiredNormals; i++)
                {
                    int idx = (int)Math.Round(i * (normalPool.Count - 1) / (double)Math.Max(1, desiredNormals - 1));
                    chosen.Add(normalPool[idx]);
                }
            }

            for (int i = 0; i < normalSlots.Count; i++)
                result[normalSlots[i]] = chosen[i];

            // Final pass: assign canonical level IDs, indices, names.
            var finalList = new List<GeneratedLevelEntry>(totalSlots);
            for (int i = 0; i < totalSlots; i++)
            {
                GeneratedLevelEntry entry = result[i];
                if (entry == null)
                    throw new InvalidOperationException($"World {world.worldId} slot {i} failed to generate.");

                if (!entry.Level.isTutorial)
                {
                    entry.Level.levelId = $"{world.worldId}_l{i + 1:D2}";
                    entry.Level.worldIndex = world.worldIndex;
                    entry.Level.levelInWorld = i;
                    string suffix = RoomSuffixes[i % RoomSuffixes.Length];
                    if (world.displayName.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                        suffix = RoomSuffixes[(i + 1) % RoomSuffixes.Length];
                    entry.Level.displayName = $"{world.displayName} {suffix}";
                }

                finalList.Add(entry);
            }

            return finalList;
        }

        private static GeneratorParams CreateParamsForWorld(WorldDefinition world, Random rng, bool isBreather, int maxAttempts)
        {
            int w = isBreather ? world.minWidth : rng.Next(world.minWidth, world.maxWidth + 1);
            int h = isBreather ? world.minHeight : rng.Next(world.minHeight, world.maxHeight + 1);

            int minW = world.minWaterAllowed;
            int maxW = world.maxWaterAllowed;

            MechanicFlags enabled = world.enabledMechanics;
            MechanicFlags required = isBreather ? MechanicFlags.None : world.primaryMechanic;

            // World 10 (Sanctuary) mixes 2 complementary mechanics per level for clean mastery puzzles.
            if (world.worldIndex == 9)
            {
                enabled = PickSanctuaryMechanics(rng, isBreather);
                required = MechanicFlags.None;
            }

            // World 2 (LockedWaterRange) explicitly restricts the water range.
            if ((enabled & MechanicFlags.LockedWaterRange) != 0)
            {
                int rangeChoice = rng.Next(3);
                if (rangeChoice == 0) { minW = 0; maxW = 2; }
                else if (rangeChoice == 1) { minW = 1; maxW = 3; }
                else { minW = 0; maxW = 1; }
            }

            return new GeneratorParams
            {
                width = w,
                height = h,
                minWater = minW,
                maxWater = maxW,
                minRafts = isBreather ? Math.Max(1, world.minRafts) : world.minRafts,
                maxRafts = isBreather ? Math.Max(1, Math.Min(2, world.maxRafts)) : world.maxRafts,
                enabledMechanics = enabled,
                requiredMechanic = required,
                minParMoves = isBreather ? world.breatherParMin : world.minParThreshold,
                maxParMoves = isBreather ? world.breatherParMax : 28,
                minWaterChanges = world.minWaterChangesRequired,
                minDistinctCells = isBreather ? 3 : 4,
                rejectWalkOnly = world.minWaterChangesRequired > 0,
                maxSolverStates = 12000,
                maxAttempts = maxAttempts
            };
        }

        private static MechanicFlags PickSanctuaryMechanics(Random rng, bool isBreather)
        {
            MechanicFlags[] pool =
            {
                MechanicFlags.LockedWaterRange,
                MechanicFlags.OneWayTiles,
                MechanicFlags.SwitchGates,
                MechanicFlags.LinkedRaftPairs,
                MechanicFlags.FragileTiles,
                MechanicFlags.RotatingStairs
            };

            MechanicFlags chosen = pool[rng.Next(pool.Length)];
            if (!isBreather)
                chosen |= pool[rng.Next(pool.Length)];
            return chosen;
        }

        private static bool MatchesRequiredMechanic(MechanicFlags required, LevelData level, SolveResult solve)
        {
            if (required == MechanicFlags.None)
                return true;

            if ((required & MechanicFlags.LockedWaterRange) != 0)
                return level.minWater > 0 || level.maxWater < GridConstants.MaxWaterLevel;
            if ((required & MechanicFlags.OneWayTiles) != 0)
                return solve.OneWayTilesUsed > 0;
            if ((required & MechanicFlags.MovingRaftRails) != 0)
                return solve.RailAdvances > 0;
            if ((required & MechanicFlags.SwitchGates) != 0)
                return solve.SwitchesToggled > 0;
            if ((required & MechanicFlags.LinkedRaftPairs) != 0)
                return solve.InvertedRaftVisits > 0;
            if ((required & MechanicFlags.FragileTiles) != 0)
                return solve.FragileTilesUsed > 0;
            if ((required & MechanicFlags.TideSteps) != 0)
                return solve.TideTriggers > 0;
            if ((required & MechanicFlags.RotatingStairs) != 0)
                return solve.StairRotations > 0;

            return true;
        }

        private static LevelData BuildCandidate(GeneratorParams p, Random rng, string levelId)
        {
            int w = p.width;
            int h = p.height;
            var level = LevelData.CreateEmpty(w, h, levelId);
            level.minWater = p.minWater;
            level.maxWater = p.maxWater;
            level.startWater = rng.Next(p.minWater, p.maxWater + 1);
            level.mechanics = p.enabledMechanics;

            // Choose well-separated Start & Goal with Start generally toward the foreground (smaller x+y)
            // and Goal toward the back (larger x+y) so tall Goal arches rise naturally behind the temple.
            GridCoord start = new GridCoord(rng.Next(0, Math.Max(1, w / 2)), rng.Next(0, h));
            GridCoord goal = new GridCoord(rng.Next(w / 2, w), rng.Next(0, h));
            if (start.ManhattanDistance(goal) < Math.Max(2, (w + h) / 3))
            {
                start = new GridCoord(0, rng.Next(0, Math.Max(1, (h + 1) / 2)));
                goal = new GridCoord(w - 1, rng.Next(h / 2, h));
            }
            if (start.x + start.y > goal.x + goal.y)
            {
                GridCoord tmp = start;
                start = goal;
                goal = tmp;
            }

            // Carve a meandering non-overlapping skeleton path from Start to Goal.
            List<GridCoord> mainPath = CarveMeanderingPath(w, h, start, goal, rng);
            if (mainPath == null || mainPath.Count < 4)
                return null;

            bool hasLinkedRafts = (p.enabledMechanics & MechanicFlags.LinkedRaftPairs) != 0;
            bool hasRails = (p.enabledMechanics & MechanicFlags.MovingRaftRails) != 0;
            bool hasSwitches = (p.enabledMechanics & MechanicFlags.SwitchGates) != 0;
            bool hasFragile = (p.enabledMechanics & MechanicFlags.FragileTiles) != 0;
            bool hasOneWay = (p.enabledMechanics & MechanicFlags.OneWayTiles) != 0;
            bool hasStairs = (p.enabledMechanics & MechanicFlags.RotatingStairs) != 0;
            bool hasTide = (p.enabledMechanics & MechanicFlags.TideSteps) != 0;

            // Partition mainPath into flat same-height plateaus separated by Rafts (MaxStepHeightDiff = 0!).
            // Every elevation change in the game uses a Raft aligned flush with neighboring terraces.
            int targetRafts = rng.Next(Math.Max(1, p.minRafts), Math.Max(Math.Max(1, p.minRafts), p.maxRafts) + 1);
            var interiorIndices = new List<int>();
            for (int i = 1; i < mainPath.Count - 1; i++)
                interiorIndices.Add(i);

            Shuffle(interiorIndices, rng);

            var raftSlots = new HashSet<int>();
            for (int i = 0; i < interiorIndices.Count && raftSlots.Count < targetRafts; i++)
            {
                int slot = interiorIndices[i];
                if (!hasLinkedRafts && (raftSlots.Contains(slot - 1) || raftSlots.Contains(slot + 1)))
                    continue;
                raftSlots.Add(slot);
            }

            if (raftSlots.Count == 0 && interiorIndices.Count > 0)
                raftSlots.Add(interiorIndices[0]);

            // Build uniform-height plateaus separated by raft slots.
            int minAllowedStoneH = p.minWater + 1;
            int maxAllowedStoneH = Math.Min(GridConstants.MaxTileHeight, p.maxWater + 1);
            if (minAllowedStoneH > maxAllowedStoneH)
            {
                minAllowedStoneH = 1;
                maxAllowedStoneH = GridConstants.MaxTileHeight;
            }

            int currentPlateauH = rng.Next(minAllowedStoneH, maxAllowedStoneH + 1);
            // Set startWater so Start is dry (and often flush with the first raft for instant intuitive play).
            level.startWater = Math.Min(p.maxWater, Math.Max(p.minWater, currentPlateauH - 1));
            level.SetCell(start, CellData.Start(currentPlateauH));

            bool placedInvertedRaft = false;
            var pathHeights = new int[mainPath.Count];
            pathHeights[0] = currentPlateauH;

            for (int i = 1; i < mainPath.Count - 1; i++)
            {
                GridCoord c = mainPath[i];
                if (raftSlots.Contains(i))
                {
                    bool invert = hasLinkedRafts && (!placedInvertedRaft || rng.Next(100) < 45);
                    if (invert) placedInvertedRaft = true;
                    level.SetCell(c, CellData.Raft(invert));
                    pathHeights[i] = 0;

                    // Choose a new distinct terrace height for the next plateau!
                    int nextH = rng.Next(minAllowedStoneH, maxAllowedStoneH + 1);
                    if (nextH == currentPlateauH && maxAllowedStoneH > minAllowedStoneH)
                        nextH = (nextH - minAllowedStoneH + 1) % (maxAllowedStoneH - minAllowedStoneH + 1) + minAllowedStoneH;
                    currentPlateauH = nextH;
                }
                else
                {
                    level.SetCell(c, CellData.Stone(currentPlateauH));
                    pathHeights[i] = currentPlateauH;
                }
            }

            level.SetCell(goal, CellData.Goal(currentPlateauH));
            pathHeights[mainPath.Count - 1] = currentPlateauH;

            // Add short flat-height branch courtyards matching their anchor terrace (adds switch/decoy space).
            var branchCells = new List<GridCoord>();
            int branchCount = rng.Next(1, 3);
            for (int b = 0; b < branchCount; b++)
            {
                int anchorIdx = rng.Next(0, mainPath.Count - 1);
                if (raftSlots.Contains(anchorIdx)) continue;
                int branchH = pathHeights[anchorIdx];
                if (branchH < 1) continue;

                GridCoord anchor = mainPath[anchorIdx];
                GridCoord cand = anchor.Step(DirectionUtility.Cardinals[rng.Next(4)]);
                if (!level.InBounds(cand) || level.GetCell(cand).type != CellType.Empty)
                    continue;

                level.SetCell(cand, CellData.Stone(branchH));
                branchCells.Add(cand);

                GridCoord cand2 = cand.Step(DirectionUtility.Cardinals[rng.Next(4)]);
                if (level.InBounds(cand2) && level.GetCell(cand2).type == CellType.Empty)
                {
                    level.SetCell(cand2, rng.Next(100) < 25 ? CellData.Raft() : CellData.Stone(branchH));
                    branchCells.Add(cand2);
                }
            }

            // Reject dense 3x3 solid stone bricks early so floating temples keep clean open water silhouettes.
            if (IsometricVisibility.HasDenseSolidBlock(level, maxSolidIn3x3: 7))
                return null;

            // Optional MovingRaftRail along a 2-3 cell water gap intersecting or adjacent to path.
            if (hasRails)
            {
                if (!TryPlaceRail(level, mainPath, raftSlots, rng))
                    return null;
            }

            // Optional Switch + Gate: place gate on the main path, switch on an accessible side cell.
            if (hasSwitches)
            {
                if (!TryPlaceSwitchAndGate(level, mainPath, branchCells, rng))
                    return null;
            }

            // Optional OneWayTiles on 1-2 stone tiles along main path matching traversal direction.
            if (hasOneWay)
            {
                PlaceOneWayTiles(level, mainPath, rng);
            }

            // Optional FragileTiles on 1-3 stone tiles along the main path.
            if (hasFragile)
            {
                PlaceFragileTiles(level, mainPath, rng);
            }

            // Optional RotatingStairs on 1-2 stone tiles along the main path (start perpendicular to force rotation!).
            if (hasStairs)
            {
                PlaceRotatingStairs(level, mainPath, rng);
            }

            // Optional TideSteps interval (auto-shift every 2..4 player moves).
            if (hasTide)
            {
                level.tideStepInterval = rng.Next(2, 5);
                level.tideStartsRising = level.startWater < level.maxWater && rng.Next(100) < 60;
            }

            // Add 1..4 scenic Pillars on Empty cells for Monument Valley temple framing,
            // strictly avoiding any cell/height that would occlude playable tiles from the camera.
            int pillarTarget = rng.Next(1, Math.Min(5, (w * h) / 5 + 1));
            for (int tries = 0; tries < pillarTarget * 8 && pillarTarget > 0; tries++)
            {
                int px = rng.Next(0, w);
                int py = rng.Next(0, h);
                if (level.GetCell(px, py).type != CellType.Empty)
                    continue;
                if (IsOnAnyRail(level, new GridCoord(px, py)))
                    continue;

                int chosenH = 0;
                int startPH = rng.Next(2, 5);
                for (int ph = startPH; ph >= 2; ph--)
                {
                    if (!IsometricVisibility.WouldPillarOccludeAnyCell(level, px, py, ph))
                    {
                        chosenH = ph;
                        break;
                    }
                }

                if (chosenH == 0)
                    continue;

                level.SetCell(px, py, CellData.Pillar(chosenH));
                pillarTarget--;
            }

            return level;
        }

        private static bool TryPlaceRail(LevelData level, List<GridCoord> mainPath, HashSet<int> raftSlots, Random rng)
        {
            // Convert one interior segment (2 consecutive cells) on the path into a moving raft rail.
            var candidates = new List<int>();
            for (int i = 1; i < mainPath.Count - 2; i++)
                candidates.Add(i);

            Shuffle(candidates, rng);

            for (int ci = 0; ci < candidates.Count; ci++)
            {
                int idx = candidates[ci];
                GridCoord stopA = mainPath[idx];
                GridCoord stopB = mainPath[idx + 1];
                if (!stopA.IsAdjacentTo(stopB))
                    continue;

                // Clear the underlying cells to Empty water so only the rail raft spans them.
                level.SetCell(stopA, CellData.Empty());
                level.SetCell(stopB, CellData.Empty());

                var stops = new List<GridCoord> { stopA, stopB };

                // Optionally extend rail by 1 extra empty cell along the same direction.
                GridCoord step = stopB - stopA;
                GridCoord stopC = stopB + step;
                if (level.InBounds(stopC) && level.GetCell(stopC).type == CellType.Empty && rng.Next(100) < 40)
                    stops.Add(stopC);

                level.rails = new[]
                {
                    new RailDef
                    {
                        railId = 0,
                        stops = stops.ToArray(),
                        startStopIndex = rng.Next(0, stops.Count)
                    }
                };
                raftSlots.Remove(idx);
                raftSlots.Remove(idx + 1);
                return true;
            }

            return false;
        }

        private static bool TryPlaceSwitchAndGate(LevelData level, List<GridCoord> mainPath, List<GridCoord> branchCells, Random rng)
        {
            // Gate belongs on a non-raft stone cell in the second half of the main path.
            var gateCandidates = new List<int>();
            for (int i = Math.Max(2, mainPath.Count / 2); i < mainPath.Count - 1; i++)
            {
                CellData c = level.GetCell(mainPath[i]);
                if (c.type == CellType.Stone && !IsOnAnyRail(level, mainPath[i]))
                    gateCandidates.Add(i);
            }

            if (gateCandidates.Count == 0)
                return false;

            int gatePathIdx = gateCandidates[rng.Next(gateCandidates.Count)];
            GridCoord gateCoord = mainPath[gatePathIdx];

            // Switch belongs on a stone cell reachable BEFORE the gate (early main path or branch).
            var switchCandidates = new List<GridCoord>();
            for (int i = 1; i < gatePathIdx; i++)
            {
                CellData c = level.GetCell(mainPath[i]);
                if (c.type == CellType.Stone && !c.isGate)
                    switchCandidates.Add(mainPath[i]);
            }

            for (int i = 0; i < branchCells.Count; i++)
            {
                CellData c = level.GetCell(branchCells[i]);
                if (c.type == CellType.Stone && !c.isGate)
                    switchCandidates.Add(branchCells[i]);
            }

            if (switchCandidates.Count == 0)
                return false;

            GridCoord switchCoord = switchCandidates[rng.Next(switchCandidates.Count)];

            CellData gate = level.GetCell(gateCoord);
            gate.isGate = true;
            gate.groupId = 0;
            gate.gateStartsOpen = false;
            level.SetCell(gateCoord, gate);

            CellData sw = level.GetCell(switchCoord);
            sw.isSwitch = true;
            sw.groupId = 0;
            level.SetCell(switchCoord, sw);

            return true;
        }

        private static void PlaceOneWayTiles(LevelData level, List<GridCoord> mainPath, Random rng)
        {
            int target = rng.Next(1, 3);
            var indices = new List<int>();
            for (int i = 1; i < mainPath.Count - 1; i++)
            {
                CellData c = level.GetCell(mainPath[i]);
                if (c.type == CellType.Stone && !c.isGate && !c.isSwitch)
                    indices.Add(i);
            }

            Shuffle(indices, rng);
            for (int k = 0; k < indices.Count && target > 0; k++)
            {
                int i = indices[k];
                GridCoord prev = mainPath[i - 1];
                GridCoord cur = mainPath[i];
                Direction dir = DirectionUtility.FromDelta(cur.x - prev.x, cur.y - prev.y);
                if (dir == Direction.None)
                    continue;

                CellData cell = level.GetCell(cur);
                cell.oneWayDir = dir;
                level.SetCell(cur, cell);
                target--;
            }
        }

        private static void PlaceFragileTiles(LevelData level, List<GridCoord> mainPath, Random rng)
        {
            int target = rng.Next(1, 4);
            var indices = new List<int>();
            for (int i = 1; i < mainPath.Count - 1; i++)
            {
                CellData c = level.GetCell(mainPath[i]);
                if (c.type == CellType.Stone && !c.isGate && !c.isSwitch)
                    indices.Add(i);
            }

            Shuffle(indices, rng);
            for (int k = 0; k < indices.Count && target > 0; k++)
            {
                GridCoord cur = mainPath[indices[k]];
                CellData cell = level.GetCell(cur);
                cell.isFragile = true;
                level.SetCell(cur, cell);
                target--;
            }
        }

        private static void PlaceRotatingStairs(LevelData level, List<GridCoord> mainPath, Random rng)
        {
            int target = rng.Next(1, 3);
            var indices = new List<int>();
            for (int i = 1; i < mainPath.Count - 1; i++)
            {
                CellData c = level.GetCell(mainPath[i]);
                if (c.type == CellType.Stone && !c.isGate && !c.isSwitch)
                    indices.Add(i);
            }

            Shuffle(indices, rng);
            for (int k = 0; k < indices.Count && target > 0; k++)
            {
                int i = indices[k];
                GridCoord prev = mainPath[i - 1];
                GridCoord cur = mainPath[i];
                GridCoord next = mainPath[i + 1];

                // Straight pass-through tiles work cleanly with rotating axes (not corners).
                bool straightNS = prev.x == cur.x && cur.x == next.x;
                bool straightEW = prev.y == cur.y && cur.y == next.y;
                if (!straightNS && !straightEW)
                    continue;

                CellData cell = level.GetCell(cur);
                cell.isRotatingStair = true;
                // Start perpendicular to path axis so player actively taps to align it.
                cell.stairStartsEastWest = straightNS;
                level.SetCell(cur, cell);
                target--;
            }
        }

        private static bool IsOnAnyRail(LevelData level, GridCoord coord)
        {
            if (level.rails == null) return false;
            for (int r = 0; r < level.rails.Length; r++)
            {
                GridCoord[] stops = level.rails[r].stops;
                if (stops == null) continue;
                for (int s = 0; s < stops.Length; s++)
                {
                    if (stops[s] == coord)
                        return true;
                }
            }
            return false;
        }

        private static List<GridCoord> CarveMeanderingPath(int w, int h, GridCoord start, GridCoord goal, Random rng)
        {
            var path = new List<GridCoord> { start };
            var visited = new HashSet<GridCoord> { start };
            int maxLen = Math.Max(5, (w + h) + rng.Next(0, 4));
            GridCoord cur = start;

            for (int step = 0; step < w * h * 2; step++)
            {
                if (cur == goal)
                    return path;

                var options = new List<GridCoord>(4);
                for (int d = 0; d < GridCoord.CardinalOffsets.Length; d++)
                {
                    GridCoord next = cur + GridCoord.CardinalOffsets[d];
                    if (next.x < 0 || next.x >= w || next.y < 0 || next.y >= h)
                        continue;
                    if (visited.Contains(next))
                        continue;
                    options.Add(next);
                }

                if (options.Count == 0)
                    return null;

                // Bias gently toward goal, with wandering for interesting silhouettes.
                options.Sort((a, b) => a.ManhattanDistance(goal).CompareTo(b.ManhattanDistance(goal)));
                GridCoord pick;
                if (path.Count >= maxLen - cur.ManhattanDistance(goal) || rng.Next(100) < 55)
                    pick = options[0];
                else
                    pick = options[rng.Next(options.Count)];

                path.Add(pick);
                visited.Add(pick);
                cur = pick;
            }

            return cur == goal ? path : null;
        }

        public static string ComputeSignature(LevelData level)
        {
            var sb = new StringBuilder(level.cells.Length * 4 + 32);
            sb.Append(level.width).Append('x').Append(level.height)
              .Append(':').Append(level.minWater).Append('-').Append(level.maxWater)
              .Append(':').Append(level.startWater).Append(':');

            for (int i = 0; i < level.cells.Length; i++)
            {
                CellData c = level.cells[i];
                sb.Append((int)c.type).Append(c.height);
                if (c.oneWayDir != Direction.None) sb.Append('o').Append((int)c.oneWayDir);
                if (c.isInvertedRaft) sb.Append('i');
                if (c.isFragile) sb.Append('f');
                if (c.isSwitch) sb.Append('s').Append(c.groupId);
                if (c.isGate) sb.Append('g').Append(c.groupId);
                if (c.isRotatingStair) sb.Append(c.stairStartsEastWest ? 'E' : 'N');
                sb.Append(',');
            }

            if (level.rails != null && level.rails.Length > 0)
            {
                sb.Append("|R");
                for (int r = 0; r < level.rails.Length; r++)
                {
                    sb.Append(level.rails[r].startStopIndex).Append(':');
                    foreach (GridCoord s in level.rails[r].stops)
                        sb.Append(s.x).Append('.').Append(s.y).Append(';');
                }
            }

            return sb.ToString();
        }

        private static void Shuffle<T>(List<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                T temp = list[i];
                list[i] = list[j];
                list[j] = temp;
            }
        }
    }
}
