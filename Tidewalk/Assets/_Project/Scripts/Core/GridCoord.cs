using System;

namespace Tidewalk.Core
{
    /// <summary>
    /// Engine-independent integer grid coordinate.
    /// </summary>
    [Serializable]
    public struct GridCoord : IEquatable<GridCoord>
    {
        public int x;
        public int y;

        public static readonly GridCoord Zero = new GridCoord(0, 0);
        public static readonly GridCoord Invalid = new GridCoord(-1, -1);

        public static readonly GridCoord[] CardinalOffsets =
        {
            new GridCoord(0, 1),
            new GridCoord(1, 0),
            new GridCoord(0, -1),
            new GridCoord(-1, 0)
        };

        public GridCoord(int x, int y)
        {
            this.x = x;
            this.y = y;
        }

        public bool IsValid => x >= 0 && y >= 0;

        public int ManhattanDistance(GridCoord other)
        {
            return Math.Abs(x - other.x) + Math.Abs(y - other.y);
        }

        public bool IsAdjacentTo(GridCoord other)
        {
            return ManhattanDistance(other) == 1;
        }

        public GridCoord Step(Direction dir)
        {
            GridCoord offset = DirectionUtility.ToOffset(dir);
            return new GridCoord(x + offset.x, y + offset.y);
        }

        public bool Equals(GridCoord other) => x == other.x && y == other.y;

        public override bool Equals(object obj) => obj is GridCoord other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                return (x * 397) ^ y;
            }
        }

        public static bool operator ==(GridCoord a, GridCoord b) => a.Equals(b);
        public static bool operator !=(GridCoord a, GridCoord b) => !a.Equals(b);
        public static GridCoord operator +(GridCoord a, GridCoord b) => new GridCoord(a.x + b.x, a.y + b.y);
        public static GridCoord operator -(GridCoord a, GridCoord b) => new GridCoord(a.x - b.x, a.y - b.y);

        public override string ToString() => $"({x},{y})";
    }
}
