using Tidewalk.Core;
using UnityEngine;

namespace Tidewalk.Runtime
{
    /// <summary>
    /// Tags each rendered tile/pillar/raft GameObject with its grid coordinate and metadata
    /// for pooling and Phase 4 tap raycasting.
    /// </summary>
    public class TileView : MonoBehaviour
    {
        public GridCoord Coord { get; private set; }
        public CellType Type { get; private set; }
        public int Height { get; private set; }
        public bool IsWalkableBase => Type == CellType.Stone || Type == CellType.Start || Type == CellType.Goal || Type == CellType.Raft;

        public void Bind(GridCoord coord, CellType type, int height)
        {
            Coord = coord;
            Type = type;
            Height = height;
        }
    }
}
