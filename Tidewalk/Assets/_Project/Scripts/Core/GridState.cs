using System;

namespace Tidewalk.Core
{
    /// <summary>
    /// Compact, allocation-free immutable snapshot of mutable gameplay state.
    /// Designed as the hash-table key for the Phase 2 BFS solver and Phase 6 hint system.
    /// </summary>
    public readonly struct GridState : IEquatable<GridState>
    {
        public readonly GridCoord PlayerPos;
        public readonly int WaterLevel;

        /// <summary>Bit i = 1 when gate group i is open (up to 32 groups).</summary>
        public readonly uint GateOpenMask;

        /// <summary>Bit (y * width + x) = 1 when a fragile cell has collapsed (supports up to 8x8).</summary>
        public readonly ulong BrokenFragileMask;

        /// <summary>Bit (y * width + x) = 1 when a rotating stair is rotated to East-West axis.</summary>
        public readonly ulong StairEastWestMask;

        /// <summary>4 bits per rail stop index (supports up to 8 rails, 16 stops each).</summary>
        public readonly uint RailPositionsPacked;

        /// <summary>Moves remaining before TideSteps triggers (0 when TideSteps disabled).</summary>
        public readonly byte MovesUntilTide;

        /// <summary>True when the next TideSteps transition raises water by +1.</summary>
        public readonly bool TideRising;

        public GridState(
            GridCoord playerPos,
            int waterLevel,
            uint gateOpenMask = 0,
            ulong brokenFragileMask = 0,
            ulong stairEastWestMask = 0,
            uint railPositionsPacked = 0,
            byte movesUntilTide = 0,
            bool tideRising = true)
        {
            PlayerPos = playerPos;
            WaterLevel = waterLevel;
            GateOpenMask = gateOpenMask;
            BrokenFragileMask = brokenFragileMask;
            StairEastWestMask = stairEastWestMask;
            RailPositionsPacked = railPositionsPacked;
            MovesUntilTide = movesUntilTide;
            TideRising = tideRising;
        }

        public int GetRailStopIndex(int railSlot)
        {
            return (int)((RailPositionsPacked >> (railSlot * 4)) & 0xFu);
        }

        public static uint PackRailStopIndex(uint packed, int railSlot, int stopIndex)
        {
            int shift = railSlot * 4;
            uint cleared = packed & ~(0xFu << shift);
            return cleared | (((uint)stopIndex & 0xFu) << shift);
        }

        public bool Equals(GridState other)
        {
            return PlayerPos.Equals(other.PlayerPos)
                   && WaterLevel == other.WaterLevel
                   && GateOpenMask == other.GateOpenMask
                   && BrokenFragileMask == other.BrokenFragileMask
                   && StairEastWestMask == other.StairEastWestMask
                   && RailPositionsPacked == other.RailPositionsPacked
                   && MovesUntilTide == other.MovesUntilTide
                   && TideRising == other.TideRising;
        }

        public override bool Equals(object obj) => obj is GridState other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = PlayerPos.GetHashCode();
                hash = (hash * 397) ^ WaterLevel;
                hash = (hash * 397) ^ (int)GateOpenMask;
                hash = (hash * 397) ^ BrokenFragileMask.GetHashCode();
                hash = (hash * 397) ^ StairEastWestMask.GetHashCode();
                hash = (hash * 397) ^ (int)RailPositionsPacked;
                hash = (hash * 397) ^ MovesUntilTide;
                hash = (hash * 397) ^ (TideRising ? 1 : 0);
                return hash;
            }
        }

        public static bool operator ==(GridState a, GridState b) => a.Equals(b);
        public static bool operator !=(GridState a, GridState b) => !a.Equals(b);

        public override string ToString() => $"State(pos={PlayerPos}, w={WaterLevel})";
    }
}
