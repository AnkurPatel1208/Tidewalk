using System;
using System.Collections.Generic;

namespace Tidewalk.Core
{
    public enum SolverActionType
    {
        Move = 0,
        SetWater = 1,
        RotateStair = 2,
        AdvanceRail = 3
    }

    /// <summary>
    /// Represents a single optimal action emitted by LevelSolver.
    /// Used both for verification and the Phase 6 Hint system.
    /// </summary>
    [Serializable]
    public readonly struct SolverAction
    {
        public readonly SolverActionType Type;
        public readonly Direction Direction;
        public readonly GridCoord TargetCoord;
        public readonly int TargetValue;

        public SolverAction(SolverActionType type, Direction direction, GridCoord targetCoord, int targetValue)
        {
            Type = type;
            Direction = direction;
            TargetCoord = targetCoord;
            TargetValue = targetValue;
        }

        public static SolverAction Move(Direction dir, GridCoord to)
            => new SolverAction(SolverActionType.Move, dir, to, 0);

        public static SolverAction SetWater(int waterLevel)
            => new SolverAction(SolverActionType.SetWater, Direction.None, GridCoord.Invalid, waterLevel);

        public static SolverAction RotateStair(GridCoord coord)
            => new SolverAction(SolverActionType.RotateStair, Direction.None, coord, 0);

        public static SolverAction AdvanceRail(int railIndex, GridCoord toStop)
            => new SolverAction(SolverActionType.AdvanceRail, Direction.None, toStop, railIndex);

        public override string ToString()
        {
            switch (Type)
            {
                case SolverActionType.Move: return $"Move({Direction} -> {TargetCoord})";
                case SolverActionType.SetWater: return $"Water({TargetValue})";
                case SolverActionType.RotateStair: return $"RotateStair({TargetCoord})";
                case SolverActionType.AdvanceRail: return $"AdvanceRail({TargetValue} -> {TargetCoord})";
                default: return Type.ToString();
            }
        }
    }

    /// <summary>
    /// Complete solver output metrics for a level or mid-game state.
    /// </summary>
    public sealed class SolveResult
    {
        public bool Solvable;
        public bool HitStateLimit;
        public int MinActions;
        public int MoveActions;
        public int WaterChanges;
        public int StairRotations;
        public int RailAdvances;
        public int VisitedStates;
        public int DistinctCellsVisited;
        public int SwitchesToggled;
        public int FragileTilesUsed;
        public int InvertedRaftVisits;
        public int OneWayTilesUsed;
        public int TideTriggers;
        public bool WalkOnlySolvable;
        public List<SolverAction> Solution = new List<SolverAction>();

        public int DifficultyScore
        {
            get
            {
                if (!Solvable) return 0;
                // Weighted heuristic combining path length, water manipulation, mechanics, and search breadth.
                int score = MinActions * 10
                            + WaterChanges * 18
                            + StairRotations * 16
                            + RailAdvances * 16
                            + SwitchesToggled * 20
                            + FragileTilesUsed * 12
                            + InvertedRaftVisits * 12
                            + OneWayTilesUsed * 8
                            + TideTriggers * 15
                            + Math.Min(VisitedStates / 6, 40);
                return score;
            }
        }
    }

    /// <summary>
    /// Exact BFS solver over full game state (player cell + water level + mechanic bitmasks).
    /// Guarantees shortest action count and emits exact hint steps for the Hint system.
    /// </summary>
    public static class LevelSolver
    {
        private readonly struct StateNode
        {
            public readonly GridState State;
            public readonly int ParentIndex;
            public readonly SolverAction Action;
            public readonly int Depth;

            public StateNode(GridState state, int parentIndex, SolverAction action, int depth)
            {
                State = state;
                ParentIndex = parentIndex;
                Action = action;
                Depth = depth;
            }
        }

        public static SolveResult Solve(LevelData level, int maxStates = 30000, bool checkWalkOnly = true)
        {
            if (!GridModel.Validate(level, out _))
                return new SolveResult { Solvable = false };

            var model = new GridModel(level);
            return SolveFromState(model, model.GetSnapshot(), maxStates, checkWalkOnly);
        }

        public static SolveResult SolveFromCurrentState(GridModel model, int maxStates = 50000)
        {
            return SolveFromState(model, model.GetSnapshot(), maxStates, checkWalkOnly: false);
        }

        public static SolveResult SolveFromState(
            GridModel model,
            in GridState startState,
            int maxStates = 30000,
            bool checkWalkOnly = false)
        {
            var result = new SolveResult();
            GridState originalState = model.GetSnapshot();

            try
            {
                if (startState.PlayerPos == model.GoalPos)
                {
                    result.Solvable = true;
                    result.MinActions = 0;
                    result.VisitedStates = 1;
                    result.DistinctCellsVisited = 1;
                    result.WalkOnlySolvable = true;
                    return result;
                }

                // Pre-collect rotating stair coordinates once for fast expansion.
                List<GridCoord> stairCoords = null;
                if (model.HasMechanic(MechanicFlags.RotatingStairs))
                {
                    stairCoords = new List<GridCoord>();
                    for (int y = 0; y < model.Height; y++)
                    {
                        for (int x = 0; x < model.Width; x++)
                        {
                            if (model.GetCell(x, y).isRotatingStair)
                                stairCoords.Add(new GridCoord(x, y));
                        }
                    }
                }

                int railCount = (model.HasMechanic(MechanicFlags.MovingRaftRails) && model.Level.rails != null)
                    ? model.Level.rails.Length
                    : 0;

                RunBfs(model, startState, allowWaterChange: true, stairCoords, railCount, maxStates, result);

                if (result.Solvable && checkWalkOnly)
                {
                    var walkOnlyResult = new SolveResult();
                    RunBfs(model, startState, allowWaterChange: false, stairCoords, railCount, Math.Min(maxStates, 8000), walkOnlyResult);
                    result.WalkOnlySolvable = walkOnlyResult.Solvable;
                }
            }
            finally
            {
                model.RestoreSnapshot(originalState);
            }

            return result;
        }

        private static void RunBfs(
            GridModel model,
            in GridState startState,
            bool allowWaterChange,
            List<GridCoord> stairCoords,
            int railCount,
            int maxStates,
            SolveResult outResult)
        {
            var nodes = new List<StateNode>(Math.Min(maxStates, 2048));
            var visited = new HashSet<GridState>(Math.Min(maxStates, 2048));

            visited.Add(startState);
            nodes.Add(new StateNode(startState, -1, default, 0));

            GridCoord goal = model.GoalPos;
            int minWater = model.MinWater;
            int maxWater = model.MaxWater;
            bool hasInverted = model.HasMechanic(MechanicFlags.LinkedRaftPairs);
            bool hasSwitches = model.HasMechanic(MechanicFlags.SwitchGates);
            bool hasFragile = model.HasMechanic(MechanicFlags.FragileTiles);
            bool hasOneWay = model.HasMechanic(MechanicFlags.OneWayTiles);

            int head = 0;
            int foundIndex = -1;

            while (head < nodes.Count)
            {
                StateNode current = nodes[head];
                GridState curState = current.State;
                int nextDepth = current.Depth + 1;

                // 1) Cardinal movement actions (N, E, S, W)
                for (int d = 0; d < DirectionUtility.Cardinals.Length; d++)
                {
                    Direction dir = DirectionUtility.Cardinals[d];
                    GridCoord nextPos = curState.PlayerPos.Step(dir);
                    if (!model.InBounds(nextPos))
                        continue;

                    model.RestoreSnapshot(curState);
                    MoveResult moveRes = model.TryStepTo(nextPos);
                    if (!moveRes.Success)
                        continue;

                    GridState nextState = model.GetSnapshot();
                    if (!visited.Add(nextState))
                        continue;

                    int nextIdx = nodes.Count;
                    nodes.Add(new StateNode(nextState, head, SolverAction.Move(dir, nextPos), nextDepth));

                    if (nextState.PlayerPos == goal)
                    {
                        foundIndex = nextIdx;
                        break;
                    }

                    if (nodes.Count >= maxStates)
                    {
                        outResult.HitStateLimit = true;
                        break;
                    }
                }

                if (foundIndex >= 0 || outResult.HitStateLimit)
                    break;

                // 2) Water level changes
                if (allowWaterChange)
                {
                    for (int w = minWater; w <= maxWater; w++)
                    {
                        if (w == curState.WaterLevel)
                            continue;

                        model.RestoreSnapshot(curState);
                        WaterChangeResult waterRes = model.TrySetWaterLevel(w);
                        if (!waterRes.Success)
                            continue;

                        GridState nextState = model.GetSnapshot();
                        if (!visited.Add(nextState))
                            continue;

                        nodes.Add(new StateNode(nextState, head, SolverAction.SetWater(w), nextDepth));

                        if (nodes.Count >= maxStates)
                        {
                            outResult.HitStateLimit = true;
                            break;
                        }
                    }

                    if (outResult.HitStateLimit)
                        break;
                }

                // 3) Rotating stairs (tap to rotate 90 deg)
                if (stairCoords != null)
                {
                    for (int s = 0; s < stairCoords.Count; s++)
                    {
                        GridCoord stairCoord = stairCoords[s];
                        model.RestoreSnapshot(curState);
                        if (!model.TryRotateStair(stairCoord))
                            continue;

                        GridState nextState = model.GetSnapshot();
                        if (!visited.Add(nextState))
                            continue;

                        nodes.Add(new StateNode(nextState, head, SolverAction.RotateStair(stairCoord), nextDepth));

                        if (nodes.Count >= maxStates)
                        {
                            outResult.HitStateLimit = true;
                            break;
                        }
                    }

                    if (outResult.HitStateLimit)
                        break;
                }

                // 4) Moving rail rafts (tap to advance stop)
                if (railCount > 0)
                {
                    for (int r = 0; r < railCount; r++)
                    {
                        model.RestoreSnapshot(curState);
                        if (!model.TryAdvanceRail(r))
                            continue;

                        GridState nextState = model.GetSnapshot();
                        if (!visited.Add(nextState))
                            continue;

                        int stopIdx = nextState.GetRailStopIndex(r);
                        GridCoord stopPos = model.Level.rails[r].stops[stopIdx];
                        int nextIdx = nodes.Count;
                        nodes.Add(new StateNode(nextState, head, SolverAction.AdvanceRail(r, stopPos), nextDepth));

                        if (nextState.PlayerPos == goal)
                        {
                            foundIndex = nextIdx;
                            break;
                        }

                        if (nodes.Count >= maxStates)
                        {
                            outResult.HitStateLimit = true;
                            break;
                        }
                    }

                    if (foundIndex >= 0 || outResult.HitStateLimit)
                        break;
                }

                head++;
            }

            outResult.VisitedStates = nodes.Count;

            if (foundIndex < 0)
            {
                outResult.Solvable = false;
                return;
            }

            // Reconstruct optimal action sequence and measure mechanic usage.
            var actions = new List<SolverAction>();
            var distinctCells = new HashSet<GridCoord>();
            int trace = foundIndex;

            while (trace > 0)
            {
                StateNode node = nodes[trace];
                StateNode parent = nodes[node.ParentIndex];
                actions.Add(node.Action);
                distinctCells.Add(node.State.PlayerPos);

                switch (node.Action.Type)
                {
                    case SolverActionType.Move:
                        outResult.MoveActions++;
                        CellData entered = model.GetCell(node.State.PlayerPos);
                        CellData left = model.GetCell(parent.State.PlayerPos);
                        if (hasInverted && entered.type == CellType.Raft && entered.isInvertedRaft)
                            outResult.InvertedRaftVisits++;
                        if (hasSwitches && entered.isSwitch && parent.State.GateOpenMask != node.State.GateOpenMask)
                            outResult.SwitchesToggled++;
                        if (hasFragile && left.isFragile && parent.State.BrokenFragileMask != node.State.BrokenFragileMask)
                            outResult.FragileTilesUsed++;
                        if (hasOneWay && entered.oneWayDir != Direction.None)
                            outResult.OneWayTilesUsed++;
                        if (node.State.WaterLevel != parent.State.WaterLevel)
                            outResult.TideTriggers++;
                        break;

                    case SolverActionType.SetWater:
                        outResult.WaterChanges++;
                        break;

                    case SolverActionType.RotateStair:
                        outResult.StairRotations++;
                        break;

                    case SolverActionType.AdvanceRail:
                        outResult.RailAdvances++;
                        break;
                }

                trace = node.ParentIndex;
            }

            distinctCells.Add(startState.PlayerPos);
            actions.Reverse();

            outResult.Solvable = true;
            outResult.Solution = actions;
            outResult.MinActions = actions.Count;
            outResult.DistinctCellsVisited = distinctCells.Count;
        }
    }
}
