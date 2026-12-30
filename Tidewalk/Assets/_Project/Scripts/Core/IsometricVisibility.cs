using System;
using System.Collections.Generic;

namespace Tidewalk.Core
{
    /// <summary>
    /// Pure-logic orthographic isometric visibility and click-occlusion validator.
    /// Matches Tidewalk's fixed camera (pitch 35.264 deg, yaw 45 deg, forward = (1, -1, 1) / sqrt(3))
    /// and tile geometry (TileSize = 1.0, HeightUnit = 0.62, Stone half-width = 0.48, Pillar half-width = 0.38).
    /// Zero UnityEngine references so Tidewalk.Core stays engine-free and testable via dotnet or EditMode.
    /// </summary>
    public static class IsometricVisibility
    {
        public const float HeightUnit = 0.62f;
        public const float StoneHalfWidth = 0.48f;
        public const float PillarHalfWidth = 0.38f;
        public const float PillarFinialExtraWorldY = 0.25f;
        public const float GoalArchExtraWorldY = 1.15f;
        public const float BlockDepthDownWorldY = 4.5f;

        // Unit ray pointing FROM any tile TOWARD the orthographic isometric camera: (-1, +1, -1) / sqrt(3).
        private const float RayDir = 0.57735027f;

        /// <summary>
        /// Returns true if any 3x3 subgrid contains more than maxSolidIn3x3 solid Stone/Start/Goal cells
        /// (prevents dense brick walls that obscure silhouettes and feel un-temple-like).
        /// </summary>
        public static bool HasDenseSolidBlock(LevelData level, int maxSolidIn3x3 = 7)
        {
            if (level == null || level.width < 3 || level.height < 3)
                return false;

            for (int y0 = 0; y0 <= level.height - 3; y0++)
            {
                for (int x0 = 0; x0 <= level.width - 3; x0++)
                {
                    int solid = 0;
                    for (int dy = 0; dy < 3; dy++)
                    {
                        for (int dx = 0; dx < 3; dx++)
                        {
                            CellType t = level.GetCell(x0 + dx, y0 + dy).type;
                            if (t == CellType.Stone || t == CellType.Start || t == CellType.Goal)
                                solid++;
                        }
                    }

                    if (solid > maxSolidIn3x3)
                        return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Finds the first non-raft cell whose rendered silhouette intersects the ray from target toward the camera.
        /// Returns GridCoord.Invalid when the target point has a completely clear line of sight and raycast path.
        /// </summary>
        public static GridCoord FindOccludingCell(
            LevelData level,
            GridCoord target,
            int targetHeightUnits,
            float extraWorldY = 0.02f,
            bool includeGoalArch = true)
        {
            int w = level.width;
            int h = level.height;
            float ox = target.x - (w - 1) * 0.5f;
            float oy = targetHeightUnits * HeightUnit + extraWorldY;
            float oz = target.y - (h - 1) * 0.5f;

            for (int by = 0; by < h; by++)
            {
                for (int bx = 0; bx < w; bx++)
                {
                    if (bx == target.x && by == target.y)
                        continue;

                    CellData cell = level.GetCell(bx, by);
                    if (cell.type == CellType.Empty || cell.type == CellType.Raft)
                        continue;

                    if (CellOccludesPoint(bx, by, cell, w, h, ox, oy, oz, includeGoalArch))
                        return new GridCoord(bx, by);
                }
            }

            return GridCoord.Invalid;
        }

        /// <summary>
        /// Returns true if placing a decorative Pillar at (px, py) with pillarHeight would occlude
        /// any existing Stone, Start, Goal, Raft, or Rail stop cell in the level.
        /// </summary>
        public static bool WouldPillarOccludeAnyCell(LevelData level, int px, int py, int pillarHeight)
        {
            int w = level.width;
            int h = level.height;
            CellData hypothetical = CellData.Pillar(pillarHeight);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (x == px && y == py)
                        continue;

                    CellData c = level.GetCell(x, y);
                    if (c.type == CellType.Empty || c.type == CellType.Pillar)
                        continue;

                    int checkH = c.type == CellType.Raft
                        ? (c.isInvertedRaft ? (4 - level.startWater) : (level.startWater + 1))
                        : c.height;

                    float ox = x - (w - 1) * 0.5f;
                    float oy = checkH * HeightUnit + 0.02f;
                    float oz = y - (h - 1) * 0.5f;

                    if (CellOccludesPoint(px, py, hypothetical, w, h, ox, oy, oz, includeGoalArch: false))
                        return true;

                    if (c.type == CellType.Start &&
                        CellOccludesPoint(px, py, hypothetical, w, h, ox, oy + 0.38f, oz, includeGoalArch: false))
                        return true;

                    // Also ensure pillars do not mask a raft at its lowest reachable height.
                    if (c.type == CellType.Raft)
                    {
                        int minH = c.isInvertedRaft ? (4 - level.maxWater) : (level.minWater + 1);
                        if (CellOccludesPoint(px, py, hypothetical, w, h, ox, minH * HeightUnit + 0.02f, oz, includeGoalArch: false))
                            return true;
                    }
                }
            }

            if (level.rails != null)
            {
                for (int r = 0; r < level.rails.Length; r++)
                {
                    GridCoord[] stops = level.rails[r].stops;
                    if (stops == null) continue;
                    for (int s = 0; s < stops.Length; s++)
                    {
                        float ox = stops[s].x - (w - 1) * 0.5f;
                        float oy = (level.startWater + 1) * HeightUnit + 0.02f;
                        float oz = stops[s].y - (h - 1) * 0.5f;
                        if (CellOccludesPoint(px, py, hypothetical, w, h, ox, oy, oz, includeGoalArch: false))
                            return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Full playability visibility audit:
        /// 1. Optional dense 3x3 brick check (for generated layouts)
        /// 2. Start (surface + traveler body) and Goal unoccluded
        /// 3. All interactive mechanic cells (Switch, Gate, RotatingStair) unoccluded
        /// 4. All Rafts & Rail stops unoccluded at startWater
        /// 5. Every Stone/Raft/Rail tile visited on the solver's optimal solution path unoccluded at its active water level
        /// </summary>
        public static bool CheckLevel(
            LevelData level,
            SolveResult solve,
            out string reason,
            bool rejectDenseBricks = true,
            bool checkAllStonesAtRest = true)
        {
            reason = null;
            string valErr = null;
            if (level == null || !GridModel.Validate(level, out valErr))
            {
                reason = valErr ?? "Invalid level";
                return false;
            }

            if (rejectDenseBricks && HasDenseSolidBlock(level, maxSolidIn3x3: 7))
            {
                reason = "Dense 3x3 solid stone wall";
                return false;
            }

            // Static tile checks
            for (int y = 0; y < level.height; y++)
            {
                for (int x = 0; x < level.width; x++)
                {
                    GridCoord coord = new GridCoord(x, y);
                    CellData c = level.GetCell(coord);

                    if (c.type == CellType.Start)
                    {
                        GridCoord bSurf = FindOccludingCell(level, coord, c.height, 0.02f);
                        if (bSurf.IsValid)
                        {
                            reason = $"Start {coord}(h{c.height}) occluded by {bSurf}";
                            return false;
                        }
                        GridCoord bBody = FindOccludingCell(level, coord, c.height, 0.40f);
                        if (bBody.IsValid)
                        {
                            reason = $"Traveler body on Start {coord}(h{c.height}) occluded by {bBody}";
                            return false;
                        }
                    }
                    else if (c.type == CellType.Goal)
                    {
                        GridCoord b = FindOccludingCell(level, coord, c.height, 0.02f, includeGoalArch: false);
                        if (b.IsValid)
                        {
                            reason = $"Goal {coord}(h{c.height}) occluded by {b}";
                            return false;
                        }
                    }
                    else if (c.type == CellType.Raft)
                    {
                        int startH = c.isInvertedRaft ? (4 - level.startWater) : (level.startWater + 1);
                        GridCoord b = FindOccludingCell(level, coord, startH, 0.02f);
                        if (b.IsValid)
                        {
                            reason = $"Raft {coord}(h{startH} @ w{level.startWater}) occluded by {b}";
                            return false;
                        }
                    }
                    else if (c.type == CellType.Stone)
                    {
                        bool important = checkAllStonesAtRest
                            || (c.isSwitch && (level.mechanics & MechanicFlags.SwitchGates) != 0)
                            || (c.isGate && (level.mechanics & MechanicFlags.SwitchGates) != 0)
                            || (c.isRotatingStair && (level.mechanics & MechanicFlags.RotatingStairs) != 0)
                            || (c.isFragile && (level.mechanics & MechanicFlags.FragileTiles) != 0)
                            || (c.oneWayDir != Direction.None && (level.mechanics & MechanicFlags.OneWayTiles) != 0);

                        if (important)
                        {
                            GridCoord b = FindOccludingCell(level, coord, c.height, 0.02f);
                            if (b.IsValid)
                            {
                                reason = $"Stone {coord}(h{c.height}) occluded by {b}";
                                return false;
                            }
                        }
                    }
                }
            }

            // Rail stops at startWater
            if (level.rails != null && (level.mechanics & MechanicFlags.MovingRaftRails) != 0)
            {
                for (int r = 0; r < level.rails.Length; r++)
                {
                    GridCoord[] stops = level.rails[r].stops;
                    if (stops == null) continue;
                    for (int s = 0; s < stops.Length; s++)
                    {
                        GridCoord b = FindOccludingCell(level, stops[s], level.startWater + 1, 0.02f);
                        if (b.IsValid)
                        {
                            reason = $"RailStop {stops[s]}(@w{level.startWater}) occluded by {b}";
                            return false;
                        }
                    }
                }
            }

            // Dynamic solution-path check (exact water level when each tile/raft/rail/stair is used)
            if (solve != null && solve.Solvable && solve.Solution != null)
            {
                var model = new GridModel(level);
                for (int i = 0; i < solve.Solution.Count; i++)
                {
                    SolverAction act = solve.Solution[i];
                    if (act.Type == SolverActionType.Move)
                    {
                        int th = model.GetTopHeight(act.TargetCoord);
                        GridCoord b = FindOccludingCell(level, act.TargetCoord, th, 0.02f);
                        if (b.IsValid)
                        {
                            reason = $"Path step {act.TargetCoord}(h{th} @ w{model.WaterLevel}) occluded by {b}";
                            return false;
                        }
                        GridCoord bBody = FindOccludingCell(level, act.TargetCoord, th, 0.40f);
                        if (bBody.IsValid)
                        {
                            reason = $"Traveler body at {act.TargetCoord}(h{th} @ w{model.WaterLevel}) occluded by {bBody}";
                            return false;
                        }
                        model.TryStepTo(act.TargetCoord);
                    }
                    else if (act.Type == SolverActionType.SetWater)
                    {
                        model.TrySetWaterLevel(act.TargetValue);
                    }
                    else if (act.Type == SolverActionType.RotateStair)
                    {
                        int sh = level.GetCell(act.TargetCoord).height;
                        GridCoord b = FindOccludingCell(level, act.TargetCoord, sh, 0.02f);
                        if (b.IsValid)
                        {
                            reason = $"RotatingStair {act.TargetCoord} occluded by {b}";
                            return false;
                        }
                        model.TryRotateStair(act.TargetCoord);
                    }
                    else if (act.Type == SolverActionType.AdvanceRail)
                    {
                        int railIdx = act.TargetValue;
                        int curStopIdx = (int)((model.RailPositionsPacked >> (railIdx * 4)) & 0xFu);
                        GridCoord curStop = level.rails[railIdx].stops[curStopIdx];
                        int rh = model.WaterLevel + 1;
                        GridCoord bCur = FindOccludingCell(level, curStop, rh, 0.02f);
                        if (bCur.IsValid)
                        {
                            reason = $"RailRaft {curStop}(h{rh} @ w{model.WaterLevel}) occluded by {bCur}";
                            return false;
                        }
                        GridCoord bDest = FindOccludingCell(level, act.TargetCoord, rh, 0.02f);
                        if (bDest.IsValid)
                        {
                            reason = $"RailDest {act.TargetCoord}(h{rh} @ w{model.WaterLevel}) occluded by {bDest}";
                            return false;
                        }
                        model.TryAdvanceRail(railIdx);
                    }
                }
            }

            return true;
        }

        private static bool CellOccludesPoint(
            int bx, int by,
            in CellData cell,
            int gridW, int gridH,
            float ox, float oy, float oz,
            bool includeGoalArch)
        {
            float halfW = cell.type == CellType.Pillar ? PillarHalfWidth : StoneHalfWidth;
            float maxY = cell.height * HeightUnit;
            if (cell.type == CellType.Pillar)
                maxY += PillarFinialExtraWorldY;
            else if (cell.type == CellType.Goal && includeGoalArch)
                maxY += GoalArchExtraWorldY;

            float minY = maxY - BlockDepthDownWorldY;
            float cx = bx - (gridW - 1) * 0.5f;
            float cz = by - (gridH - 1) * 0.5f;

            return RayIntersectsAabb(
                ox, oy, oz,
                -RayDir, RayDir, -RayDir,
                cx - halfW, minY, cz - halfW,
                cx + halfW, maxY, cz + halfW);
        }

        private static bool RayIntersectsAabb(
            float ox, float oy, float oz,
            float dx, float dy, float dz,
            float minX, float minY, float minZ,
            float maxX, float maxY, float maxZ)
        {
            float tMin = float.NegativeInfinity;
            float tMax = float.PositiveInfinity;

            // X slab
            float tx1 = (minX - ox) / dx;
            float tx2 = (maxX - ox) / dx;
            if (tx1 > tx2) { float tmp = tx1; tx1 = tx2; tx2 = tmp; }
            if (tx1 > tMin) tMin = tx1;
            if (tx2 < tMax) tMax = tx2;
            if (tMin > tMax) return false;

            // Y slab
            float ty1 = (minY - oy) / dy;
            float ty2 = (maxY - oy) / dy;
            if (ty1 > ty2) { float tmp = ty1; ty1 = ty2; ty2 = tmp; }
            if (ty1 > tMin) tMin = ty1;
            if (ty2 < tMax) tMax = ty2;
            if (tMin > tMax) return false;

            // Z slab
            float tz1 = (minZ - oz) / dz;
            float tz2 = (maxZ - oz) / dz;
            if (tz1 > tz2) { float tmp = tz1; tz1 = tz2; tz2 = tmp; }
            if (tz1 > tMin) tMin = tz1;
            if (tz2 < tMax) tMax = tz2;
            if (tMin > tMax) return false;

            return tMin > 0.05f;
        }
    }
}
