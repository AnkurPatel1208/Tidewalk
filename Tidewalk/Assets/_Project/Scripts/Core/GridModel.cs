using System;
using System.Collections.Generic;

namespace Tidewalk.Core
{
    /// <summary>
    /// Pure C# rules engine for Tidewalk (zero UnityEngine / MonoBehaviour dependencies).
    /// Supports zero-allocation BFS pathfinding, immutable state snapshots for the solver,
    /// and extensible bitmask hooks for Worlds 2-10 mechanics.
    /// </summary>
    public sealed class GridModel
    {
        private readonly LevelData _level;
        private readonly int _width;
        private readonly int _height;
        private readonly int _cellCount;
        private readonly CellData[] _cells;

        private readonly GridCoord _startPos;
        private readonly GridCoord _goalPos;

        // Mutable runtime state
        private GridCoord _playerPos;
        private int _waterLevel;
        private bool _isWalking;
        private uint _gateOpenMask;
        private ulong _brokenFragileMask;
        private ulong _stairEastWestMask;
        private uint _railPositionsPacked;
        private byte _movesUntilTide;
        private bool _tideRising;

        // Counters for UI / star ratings
        private int _moveCount;
        private int _waterChangeCount;

        // Initial mechanic masks captured at construction for fast Reset()
        private readonly uint _initialGateOpenMask;
        private readonly ulong _initialStairEastWestMask;
        private readonly uint _initialRailPositionsPacked;
        private readonly byte _initialMovesUntilTide;
        private readonly bool _initialTideRising;

        // Reusable zero-allocation BFS buffers
        private readonly int[] _bfsQueue;
        private readonly int[] _bfsVisitedStamp;
        private readonly int[] _bfsParent;
        private int _currentStamp;

        public LevelData Level => _level;
        public int Width => _width;
        public int Height => _height;
        public int CellCount => _cellCount;
        public int MinWater => _level.minWater;
        public int MaxWater => _level.maxWater;
        public int StartWater => _level.startWater;
        public MechanicFlags Mechanics => _level.mechanics;

        public GridCoord StartPos => _startPos;
        public GridCoord GoalPos => _goalPos;
        public GridCoord PlayerPos => _playerPos;
        public int WaterLevel => _waterLevel;
        public bool IsWalking => _isWalking;
        public int MoveCount => _moveCount;
        public int WaterChangeCount => _waterChangeCount;
        public int TotalActionCount => _moveCount + _waterChangeCount;
        public uint GateOpenMask => _gateOpenMask;
        public ulong BrokenFragileMask => _brokenFragileMask;
        public ulong StairEastWestMask => _stairEastWestMask;
        public uint RailPositionsPacked => _railPositionsPacked;
        public int MovesUntilTide => _movesUntilTide;
        public bool TideRising => _tideRising;

        public bool HasWon => _playerPos == _goalPos;

        public GridModel(LevelData level)
        {
            if (!Validate(level, out string error))
                throw new ArgumentException($"Invalid LevelData: {error}", nameof(level));

            _level = level;
            _width = level.width;
            _height = level.height;
            _cellCount = _width * _height;
            _cells = level.cells;

            _startPos = GridCoord.Invalid;
            _goalPos = GridCoord.Invalid;

            uint gateMask = 0u;
            ulong stairMask = 0UL;

            for (int y = 0; y < _height; y++)
            {
                for (int x = 0; x < _width; x++)
                {
                    int idx = ToIndex(x, y);
                    CellData cell = _cells[idx];

                    if (cell.type == CellType.Start)
                        _startPos = new GridCoord(x, y);
                    else if (cell.type == CellType.Goal)
                        _goalPos = new GridCoord(x, y);

                    if (cell.isGate && cell.groupId >= 0 && cell.groupId < 32 && cell.gateStartsOpen)
                        gateMask |= (1u << cell.groupId);

                    if (cell.isRotatingStair && cell.stairStartsEastWest && idx < GridConstants.MaxBitmaskCells)
                        stairMask |= (1UL << idx);
                }
            }

            uint railMask = 0u;
            if (level.rails != null)
            {
                int railCount = Math.Min(level.rails.Length, 8);
                for (int i = 0; i < railCount; i++)
                {
                    railMask = GridState.PackRailStopIndex(railMask, i, level.rails[i].startStopIndex);
                }
            }

            _initialGateOpenMask = gateMask;
            _initialStairEastWestMask = stairMask;
            _initialRailPositionsPacked = railMask;
            _initialMovesUntilTide = (byte)(HasMechanic(MechanicFlags.TideSteps) && level.tideStepInterval > 0
                ? Math.Min(level.tideStepInterval, 255)
                : 0);
            _initialTideRising = level.tideStartsRising;

            _bfsQueue = new int[_cellCount];
            _bfsVisitedStamp = new int[_cellCount];
            _bfsParent = new int[_cellCount];
            _currentStamp = 0;

            Reset();
        }

        public static bool Validate(LevelData level, out string error)
        {
            if (level == null)
            {
                error = "LevelData is null.";
                return false;
            }

            if (level.width <= 0 || level.height <= 0)
            {
                error = $"Grid dimensions must be positive (got {level.width}x{level.height}).";
                return false;
            }

            if (level.width > GridConstants.MaxGridDimension || level.height > GridConstants.MaxGridDimension)
            {
                error = $"Grid dimensions exceed MaxGridDimension ({GridConstants.MaxGridDimension}).";
                return false;
            }

            int expectedCells = level.width * level.height;
            if (level.cells == null || level.cells.Length != expectedCells)
            {
                error = $"Expected {expectedCells} cells, got {(level.cells == null ? 0 : level.cells.Length)}.";
                return false;
            }

            if (level.minWater < GridConstants.MinWaterLevel || level.maxWater > GridConstants.MaxWaterLevel || level.minWater > level.maxWater)
            {
                error = $"Invalid water range [{level.minWater}..{level.maxWater}].";
                return false;
            }

            if (level.startWater < level.minWater || level.startWater > level.maxWater)
            {
                error = $"startWater ({level.startWater}) must be within [{level.minWater}..{level.maxWater}].";
                return false;
            }

            int startCount = 0;
            int goalCount = 0;
            CellData startCell = default;

            for (int i = 0; i < level.cells.Length; i++)
            {
                CellData c = level.cells[i];

                if (c.type == CellType.Stone || c.type == CellType.Pillar || c.type == CellType.Start || c.type == CellType.Goal)
                {
                    if (c.height < GridConstants.MinTileHeight || c.height > GridConstants.MaxTileHeight)
                    {
                        error = $"Cell index {i} ({c.type}) has height {c.height} outside [{GridConstants.MinTileHeight}..{GridConstants.MaxTileHeight}].";
                        return false;
                    }
                }

                if (c.type == CellType.Start)
                {
                    startCount++;
                    startCell = c;
                }
                else if (c.type == CellType.Goal)
                {
                    goalCount++;
                }

                if (c.isGate && (c.groupId < 0 || c.groupId >= 32))
                {
                    error = $"Gate cell at index {i} has invalid groupId {c.groupId} (expected 0..31).";
                    return false;
                }

                if (c.isSwitch && (c.groupId < 0 || c.groupId >= 32))
                {
                    error = $"Switch cell at index {i} has invalid groupId {c.groupId} (expected 0..31).";
                    return false;
                }
            }

            if (startCount != 1)
            {
                error = $"Level must contain exactly 1 Start cell (found {startCount}).";
                return false;
            }

            if (goalCount != 1)
            {
                error = $"Level must contain exactly 1 Goal cell (found {goalCount}).";
                return false;
            }

            if (startCell.height <= level.startWater)
            {
                error = $"Start cell (height {startCell.height}) is flooded at startWater ({level.startWater}).";
                return false;
            }

            if (level.rails != null)
            {
                if (level.rails.Length > 8)
                {
                    error = $"At most 8 rails are supported (found {level.rails.Length}).";
                    return false;
                }

                for (int r = 0; r < level.rails.Length; r++)
                {
                    RailDef rail = level.rails[r];
                    if (rail.stops == null || rail.stops.Length < 2 || rail.stops.Length > 16)
                    {
                        error = $"Rail {r} must have 2..16 stops.";
                        return false;
                    }

                    if (rail.startStopIndex < 0 || rail.startStopIndex >= rail.stops.Length)
                    {
                        error = $"Rail {r} startStopIndex ({rail.startStopIndex}) is out of range.";
                        return false;
                    }

                    for (int s = 0; s < rail.stops.Length; s++)
                    {
                        GridCoord stop = rail.stops[s];
                        if (!level.InBounds(stop.x, stop.y))
                        {
                            error = $"Rail {r} stop {s} ({stop}) is out of bounds.";
                            return false;
                        }
                    }
                }
            }

            error = null;
            return true;
        }

        public bool HasMechanic(MechanicFlags flag) => (_level.mechanics & flag) != 0;

        public void Reset()
        {
            _playerPos = _startPos;
            _waterLevel = _level.startWater;
            _isWalking = false;
            _gateOpenMask = _initialGateOpenMask;
            _brokenFragileMask = 0UL;
            _stairEastWestMask = _initialStairEastWestMask;
            _railPositionsPacked = _initialRailPositionsPacked;
            _movesUntilTide = _initialMovesUntilTide;
            _tideRising = _initialTideRising;
            _moveCount = 0;
            _waterChangeCount = 0;
        }

        public GridState GetSnapshot()
        {
            return new GridState(
                _playerPos,
                _waterLevel,
                _gateOpenMask,
                _brokenFragileMask,
                _stairEastWestMask,
                _railPositionsPacked,
                _movesUntilTide,
                _tideRising);
        }

        public void RestoreSnapshot(in GridState state)
        {
            _playerPos = state.PlayerPos;
            _waterLevel = state.WaterLevel;
            _gateOpenMask = state.GateOpenMask;
            _brokenFragileMask = state.BrokenFragileMask;
            _stairEastWestMask = state.StairEastWestMask;
            _railPositionsPacked = state.RailPositionsPacked;
            _movesUntilTide = state.MovesUntilTide;
            _tideRising = state.TideRising;
            _isWalking = false;
        }

        public bool InBounds(int x, int y) => x >= 0 && x < _width && y >= 0 && y < _height;

        public bool InBounds(GridCoord coord) => InBounds(coord.x, coord.y);

        public int ToIndex(int x, int y) => y * _width + x;

        public int ToIndex(GridCoord coord) => coord.y * _width + coord.x;

        public GridCoord FromIndex(int index) => new GridCoord(index % _width, index / _width);

        public ref readonly CellData GetCell(int x, int y) => ref _cells[y * _width + x];

        public ref readonly CellData GetCell(GridCoord coord) => ref _cells[coord.y * _width + coord.x];

        public void SetWalking(bool isWalking) => _isWalking = isWalking;

        /// <summary>
        /// Returns true if a moving rail raft is currently stationed at coord.
        /// </summary>
        public bool HasRailRaftAt(GridCoord coord, uint railPositionsPacked)
        {
            if (!HasMechanic(MechanicFlags.MovingRaftRails) || _level.rails == null || _level.rails.Length == 0)
                return false;

            int count = _level.rails.Length;
            for (int r = 0; r < count; r++)
            {
                int stopIdx = (int)((railPositionsPacked >> (r * 4)) & 0xFu);
                GridCoord stopPos = _level.rails[r].stops[stopIdx];
                if (stopPos == coord)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Returns the top surface height of a cell at the current water level.
        /// </summary>
        public int GetTopHeight(GridCoord coord)
        {
            return GetTopHeightAt(coord, _waterLevel, _railPositionsPacked);
        }

        /// <summary>
        /// Returns the top surface height of a cell at a hypothetical water level.
        /// </summary>
        public int GetTopHeightAt(GridCoord coord, int waterLevel)
        {
            return GetTopHeightAt(coord, waterLevel, _railPositionsPacked);
        }

        public int GetTopHeightAt(GridCoord coord, int waterLevel, uint railPositionsPacked)
        {
            if (!InBounds(coord))
                return 0;

            if (HasRailRaftAt(coord, railPositionsPacked))
                return waterLevel + 1;

            CellData cell = _cells[ToIndex(coord)];
            switch (cell.type)
            {
                case CellType.Raft:
                    if (cell.isInvertedRaft && HasMechanic(MechanicFlags.LinkedRaftPairs))
                        return (GridConstants.MaxWaterLevel - waterLevel) + 1;
                    return waterLevel + 1;

                case CellType.Stone:
                case CellType.Start:
                case CellType.Goal:
                case CellType.Pillar:
                    return cell.height;

                case CellType.Empty:
                default:
                    return 0;
            }
        }

        /// <summary>
        /// Returns true if a Stone/Start/Goal tile is submerged at the specified water level.
        /// Rafts float and are never considered flooded.
        /// </summary>
        public bool IsFlooded(GridCoord coord, int waterLevel)
        {
            if (!InBounds(coord))
                return false;

            CellData cell = _cells[ToIndex(coord)];
            switch (cell.type)
            {
                case CellType.Stone:
                case CellType.Start:
                case CellType.Goal:
                    return cell.height <= waterLevel;
                case CellType.Empty:
                    return true;
                default:
                    return false;
            }
        }

        public bool IsFlooded(GridCoord coord) => IsFlooded(coord, _waterLevel);

        public bool IsWalkable(GridCoord coord)
        {
            return IsWalkableAt(coord, _waterLevel, _gateOpenMask, _brokenFragileMask, _railPositionsPacked);
        }

        public bool IsWalkableAtWater(GridCoord coord, int waterLevel)
        {
            return IsWalkableAt(coord, waterLevel, _gateOpenMask, _brokenFragileMask, _railPositionsPacked);
        }

        public bool IsWalkableAt(
            GridCoord coord,
            int waterLevel,
            uint gateOpenMask,
            ulong brokenFragileMask,
            uint railPositionsPacked)
        {
            if (!InBounds(coord))
                return false;

            if (HasRailRaftAt(coord, railPositionsPacked))
                return true;

            int idx = ToIndex(coord);
            CellData cell = _cells[idx];

            if (HasMechanic(MechanicFlags.FragileTiles) && cell.isFragile && idx < GridConstants.MaxBitmaskCells)
            {
                if ((brokenFragileMask & (1UL << idx)) != 0UL)
                    return false;
            }

            if (HasMechanic(MechanicFlags.SwitchGates) && cell.isGate && cell.groupId >= 0)
            {
                if ((gateOpenMask & (1u << cell.groupId)) == 0u)
                    return false;
            }

            switch (cell.type)
            {
                case CellType.Raft:
                    return true;

                case CellType.Stone:
                case CellType.Start:
                case CellType.Goal:
                    return cell.height > waterLevel;

                case CellType.Empty:
                case CellType.Pillar:
                default:
                    return false;
            }
        }

        public bool CanStep(GridCoord from, GridCoord to)
        {
            return CanStepCore(
                from,
                to,
                _waterLevel,
                _gateOpenMask,
                _brokenFragileMask,
                _stairEastWestMask,
                _railPositionsPacked,
                out _);
        }

        public bool CanStepAtState(GridCoord from, GridCoord to, in GridState state)
        {
            return CanStepCore(
                from,
                to,
                state.WaterLevel,
                state.GateOpenMask,
                state.BrokenFragileMask,
                state.StairEastWestMask,
                state.RailPositionsPacked,
                out _);
        }

        private bool CanStepCore(
            GridCoord from,
            GridCoord to,
            int waterLevel,
            uint gateOpenMask,
            ulong brokenFragileMask,
            ulong stairEastWestMask,
            uint railPositionsPacked,
            out MoveFailureReason reason)
        {
            if (!InBounds(from) || !InBounds(to))
            {
                reason = MoveFailureReason.OutOfBounds;
                return false;
            }

            if (from == to)
            {
                reason = MoveFailureReason.SameCell;
                return false;
            }

            if (!from.IsAdjacentTo(to))
            {
                reason = MoveFailureReason.NotAdjacent;
                return false;
            }

            int toIdx = ToIndex(to);
            CellData toCell = _cells[toIdx];

            if (HasMechanic(MechanicFlags.FragileTiles) && toCell.isFragile && toIdx < GridConstants.MaxBitmaskCells)
            {
                if ((brokenFragileMask & (1UL << toIdx)) != 0UL)
                {
                    reason = MoveFailureReason.BlockedByFragile;
                    return false;
                }
            }

            if (HasMechanic(MechanicFlags.SwitchGates) && toCell.isGate && toCell.groupId >= 0)
            {
                if ((gateOpenMask & (1u << toCell.groupId)) == 0u)
                {
                    reason = MoveFailureReason.BlockedByGate;
                    return false;
                }
            }

            if (!IsWalkableAt(to, waterLevel, gateOpenMask, brokenFragileMask, railPositionsPacked))
            {
                reason = MoveFailureReason.NotWalkable;
                return false;
            }

            Direction moveDir = DirectionUtility.FromDelta(to.x - from.x, to.y - from.y);
            int fromIdx = ToIndex(from);
            CellData fromCell = _cells[fromIdx];

            if (HasMechanic(MechanicFlags.OneWayTiles))
            {
                if (toCell.oneWayDir != Direction.None && moveDir != toCell.oneWayDir)
                {
                    reason = MoveFailureReason.BlockedByOneWay;
                    return false;
                }

                if (fromCell.oneWayDir != Direction.None && moveDir == DirectionUtility.Opposite(fromCell.oneWayDir))
                {
                    reason = MoveFailureReason.BlockedByOneWay;
                    return false;
                }
            }

            if (HasMechanic(MechanicFlags.RotatingStairs))
            {
                bool isHorizontalMove = moveDir == Direction.East || moveDir == Direction.West;
                if (fromCell.isRotatingStair && fromIdx < GridConstants.MaxBitmaskCells)
                {
                    bool stairIsEW = (stairEastWestMask & (1UL << fromIdx)) != 0UL;
                    if (isHorizontalMove != stairIsEW)
                    {
                        reason = MoveFailureReason.BlockedByStairAxis;
                        return false;
                    }
                }

                if (toCell.isRotatingStair && toIdx < GridConstants.MaxBitmaskCells)
                {
                    bool stairIsEW = (stairEastWestMask & (1UL << toIdx)) != 0UL;
                    if (isHorizontalMove != stairIsEW)
                    {
                        reason = MoveFailureReason.BlockedByStairAxis;
                        return false;
                    }
                }
            }

            int fromHeight = GetTopHeightAt(from, waterLevel, railPositionsPacked);
            int toHeight = GetTopHeightAt(to, waterLevel, railPositionsPacked);
            if (Math.Abs(toHeight - fromHeight) > GridConstants.MaxStepHeightDiff)
            {
                reason = MoveFailureReason.HeightDiffTooLarge;
                return false;
            }

            reason = MoveFailureReason.None;
            return true;
        }

        public bool CanChangeWater(int targetWater, out WaterChangeFailureReason failureReason)
        {
            if (HasWon)
            {
                failureReason = WaterChangeFailureReason.LevelWon;
                return false;
            }

            if (_isWalking)
            {
                failureReason = WaterChangeFailureReason.PlayerWalking;
                return false;
            }

            if (targetWater < GridConstants.MinWaterLevel || targetWater > GridConstants.MaxWaterLevel)
            {
                failureReason = WaterChangeFailureReason.OutOfRange;
                return false;
            }

            if (targetWater < _level.minWater || targetWater > _level.maxWater)
            {
                failureReason = WaterChangeFailureReason.LockedByLevelRange;
                return false;
            }

            if (targetWater == _waterLevel)
            {
                failureReason = WaterChangeFailureReason.NoChange;
                return false;
            }

            if (!IsWalkableAtWater(_playerPos, targetWater))
            {
                failureReason = WaterChangeFailureReason.WouldFloodPlayer;
                return false;
            }

            failureReason = WaterChangeFailureReason.None;
            return true;
        }

        public WaterChangeResult TrySetWaterLevel(int targetWater)
        {
            if (!CanChangeWater(targetWater, out WaterChangeFailureReason reason))
                return WaterChangeResult.Fail(_waterLevel, reason);

            int previous = _waterLevel;
            _waterLevel = targetWater;
            _waterChangeCount++;
            return WaterChangeResult.Ok(previous, _waterLevel);
        }

        public MoveResult TryStep(Direction dir)
        {
            if (dir == Direction.None)
                return MoveResult.Fail(_playerPos, _playerPos, MoveFailureReason.SameCell);

            return TryStepTo(_playerPos.Step(dir));
        }

        public MoveResult TryStepTo(GridCoord to)
        {
            if (HasWon)
                return MoveResult.Fail(_playerPos, to, MoveFailureReason.LevelWon);

            GridCoord from = _playerPos;
            if (!CanStepCore(
                    from,
                    to,
                    _waterLevel,
                    _gateOpenMask,
                    _brokenFragileMask,
                    _stairEastWestMask,
                    _railPositionsPacked,
                    out MoveFailureReason reason))
            {
                return MoveResult.Fail(from, to, reason);
            }

            // Fragile tile collapses after the player steps off it.
            int fromIdx = ToIndex(from);
            if (HasMechanic(MechanicFlags.FragileTiles) && _cells[fromIdx].isFragile && fromIdx < GridConstants.MaxBitmaskCells)
                _brokenFragileMask |= (1UL << fromIdx);

            _playerPos = to;
            _moveCount++;

            // Switch toggles all gates matching its groupId.
            int toIdx = ToIndex(to);
            CellData toCell = _cells[toIdx];
            if (HasMechanic(MechanicFlags.SwitchGates) && toCell.isSwitch && toCell.groupId >= 0)
                _gateOpenMask ^= (1u << toCell.groupId);

            // Optional TideSteps hook.
            if (HasMechanic(MechanicFlags.TideSteps) && _level.tideStepInterval > 0 && !HasWon)
                TickTideStep();

            return MoveResult.Ok(from, to, HasWon);
        }

        /// <summary>
        /// Rotates a rotating stair tile 90 degrees if the player is not currently walking or winning.
        /// </summary>
        public bool TryRotateStair(GridCoord coord)
        {
            if (!HasMechanic(MechanicFlags.RotatingStairs) || _isWalking || HasWon || !InBounds(coord))
                return false;

            int idx = ToIndex(coord);
            if (!_cells[idx].isRotatingStair || idx >= GridConstants.MaxBitmaskCells)
                return false;

            _stairEastWestMask ^= (1UL << idx);
            _moveCount++;
            return true;
        }

        /// <summary>
        /// Advances a rail raft by one stop (ping-pong between 0 and stops.Length - 1).
        /// Carries the player along if standing on the raft.
        /// </summary>
        public bool TryAdvanceRail(int railIndex)
        {
            if (!HasMechanic(MechanicFlags.MovingRaftRails) || _isWalking || HasWon)
                return false;

            if (_level.rails == null || railIndex < 0 || railIndex >= _level.rails.Length)
                return false;

            RailDef rail = _level.rails[railIndex];
            int currentStop = (int)((_railPositionsPacked >> (railIndex * 4)) & 0xFu);
            int nextStop = (currentStop + 1) % rail.stops.Length;

            GridCoord fromStop = rail.stops[currentStop];
            GridCoord toStop = rail.stops[nextStop];

            _railPositionsPacked = GridState.PackRailStopIndex(_railPositionsPacked, railIndex, nextStop);
            if (_playerPos == fromStop)
                _playerPos = toStop;

            _moveCount++;
            return true;
        }

        private void TickTideStep()
        {
            if (_movesUntilTide > 0)
                _movesUntilTide--;

            if (_movesUntilTide > 0)
                return;

            _movesUntilTide = (byte)Math.Min(_level.tideStepInterval, 255);

            int nextWater = _waterLevel + (_tideRising ? 1 : -1);
            if (nextWater > _level.maxWater)
            {
                _tideRising = false;
                nextWater = Math.Max(_level.minWater, _waterLevel - 1);
            }
            else if (nextWater < _level.minWater)
            {
                _tideRising = true;
                nextWater = Math.Min(_level.maxWater, _waterLevel + 1);
            }

            if (nextWater != _waterLevel && IsWalkableAtWater(_playerPos, nextWater))
                _waterLevel = nextWater;
        }

        /// <summary>
        /// Finds the shortest 4-directional path from PlayerPos to target at the current state using BFS.
        /// Zero heap allocations per call when passing a pre-sized List&lt;GridCoord&gt;.
        /// Output excludes PlayerPos and includes target.
        /// </summary>
        public bool FindPath(GridCoord target, List<GridCoord> outPath)
        {
            return FindPathFrom(_playerPos, target, outPath);
        }

        /// <summary>
        /// Finds the shortest 4-directional path between any two cells at the current state using BFS.
        /// Output excludes start and includes target.
        /// </summary>
        public bool FindPathFrom(GridCoord start, GridCoord target, List<GridCoord> outPath)
        {
            if (outPath == null)
                throw new ArgumentNullException(nameof(outPath));

            outPath.Clear();

            if (!InBounds(start) || !InBounds(target) || start == target)
                return false;

            if (!IsWalkable(target))
                return false;

            AdvanceBfsStamp();

            int startIdx = ToIndex(start);
            int targetIdx = ToIndex(target);

            int head = 0;
            int tail = 0;

            _bfsVisitedStamp[startIdx] = _currentStamp;
            _bfsParent[startIdx] = -1;
            _bfsQueue[tail++] = startIdx;

            bool found = false;

            while (head < tail)
            {
                int currentIdx = _bfsQueue[head++];
                if (currentIdx == targetIdx)
                {
                    found = true;
                    break;
                }

                GridCoord current = FromIndex(currentIdx);

                for (int d = 0; d < GridCoord.CardinalOffsets.Length; d++)
                {
                    GridCoord offset = GridCoord.CardinalOffsets[d];
                    GridCoord neighbor = new GridCoord(current.x + offset.x, current.y + offset.y);
                    if (!InBounds(neighbor))
                        continue;

                    int neighborIdx = ToIndex(neighbor);
                    if (_bfsVisitedStamp[neighborIdx] == _currentStamp)
                        continue;

                    if (!CanStep(current, neighbor))
                        continue;

                    _bfsVisitedStamp[neighborIdx] = _currentStamp;
                    _bfsParent[neighborIdx] = currentIdx;
                    _bfsQueue[tail++] = neighborIdx;
                }
            }

            if (!found)
                return false;

            // Reconstruct path from target back to start (excluding start).
            int trace = targetIdx;
            while (trace != startIdx && trace != -1)
            {
                outPath.Add(FromIndex(trace));
                trace = _bfsParent[trace];
            }

            outPath.Reverse();
            return true;
        }

        /// <summary>
        /// Immediately moves along a BFS path to target (useful for tests or instant simulation).
        /// For animated movement, call FindPath() and walk step-by-step via TryStepTo().
        /// </summary>
        public bool TryMoveTo(GridCoord target, List<GridCoord> pathBuffer)
        {
            if (HasWon || !FindPath(target, pathBuffer))
                return false;

            for (int i = 0; i < pathBuffer.Count; i++)
            {
                MoveResult res = TryStepTo(pathBuffer[i]);
                if (!res.Success)
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Populates outReachable with all cells currently reachable from PlayerPos (excluding PlayerPos).
        /// </summary>
        public void GetReachableCells(List<GridCoord> outReachable)
        {
            if (outReachable == null)
                throw new ArgumentNullException(nameof(outReachable));

            outReachable.Clear();
            AdvanceBfsStamp();

            int startIdx = ToIndex(_playerPos);
            int head = 0;
            int tail = 0;

            _bfsVisitedStamp[startIdx] = _currentStamp;
            _bfsQueue[tail++] = startIdx;

            while (head < tail)
            {
                int currentIdx = _bfsQueue[head++];
                GridCoord current = FromIndex(currentIdx);

                for (int d = 0; d < GridCoord.CardinalOffsets.Length; d++)
                {
                    GridCoord offset = GridCoord.CardinalOffsets[d];
                    GridCoord neighbor = new GridCoord(current.x + offset.x, current.y + offset.y);
                    if (!InBounds(neighbor))
                        continue;

                    int neighborIdx = ToIndex(neighbor);
                    if (_bfsVisitedStamp[neighborIdx] == _currentStamp)
                        continue;

                    if (!CanStep(current, neighbor))
                        continue;

                    _bfsVisitedStamp[neighborIdx] = _currentStamp;
                    _bfsQueue[tail++] = neighborIdx;
                    outReachable.Add(neighbor);
                }
            }
        }

        private void AdvanceBfsStamp()
        {
            _currentStamp++;
            if (_currentStamp == int.MaxValue || _currentStamp <= 0)
            {
                Array.Clear(_bfsVisitedStamp, 0, _bfsVisitedStamp.Length);
                _currentStamp = 1;
            }
        }
    }
}
