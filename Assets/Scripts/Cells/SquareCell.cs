using Assets.Scripts.Core;
using Assets.Scripts.Shared.Enums;

namespace Assets.Scripts.Cells
{
    /// <summary>
    /// A cell with four edges (North, East, South, West).
    /// Used in rectangular grid mazes.
    /// </summary>
    public class SquareCell : CellBase
    {
        #region Properties

        public override int EdgeCount => 4;

        /// <summary>
        /// Grid X coordinate.
        /// </summary>
        public int X { get; }

        /// <summary>
        /// Grid Y coordinate.
        /// </summary>
        public int Y { get; }

        // Convenience accessors for neighbors
        public CellBase North => GetNeighbor((int)SquareDirection.North);
        public CellBase East => GetNeighbor((int)SquareDirection.East);
        public CellBase South => GetNeighbor((int)SquareDirection.South);
        public CellBase West => GetNeighbor((int)SquareDirection.West);

        // Convenience accessors for walls
        public bool HasNorthWall => HasWall((int)SquareDirection.North);
        public bool HasEastWall => HasWall((int)SquareDirection.East);
        public bool HasSouthWall => HasWall((int)SquareDirection.South);
        public bool HasWestWall => HasWall((int)SquareDirection.West);

        #endregion

        #region Constructor

        public SquareCell(int id, int x, int y) : base(id)
        {
            X = x;
            Y = y;
        }

        #endregion
    }
}