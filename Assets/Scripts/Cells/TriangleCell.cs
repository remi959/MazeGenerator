using Assets.Scripts.Core;
using Assets.Scripts.Shared.Enums;

namespace Assets.Scripts.Cells
{
    /// <summary>
    /// A cell with three edges for triangular grids.
    /// Triangles alternate between pointing up (△) and pointing down (▽).
    /// 
    /// Upward triangle (△):       Downward triangle (▽):
    ///        /\                        ____
    ///       /  \                      \    /
    ///      /____\                      \  /
    ///    W   S    E                   W  N  E
    /// 
    /// Directions:
    /// - East (0): Right edge - both orientations
    /// - West (1): Left edge - both orientations  
    /// - South (2): Bottom edge - upward triangles only
    /// - North (3): Top edge - downward triangles only
    /// 
    /// NOTE: EdgeCount is 4 (not 3) because we need to store neighbors
    /// for all possible directions (0-3), even though each triangle
    /// only uses 3 of them based on its orientation.
    /// </summary>
    public class TriangleCell : CellBase
    {
        #region Properties

        /// <summary>
        /// Number of possible direction slots.
        /// Set to 4 to accommodate East(0), West(1), South(2), North(3).
        /// Each individual triangle only uses 3 edges, but upward and
        /// downward triangles use different subsets of directions.
        /// </summary>
        public override int EdgeCount => 4;

        /// <summary>
        /// Grid X coordinate.
        /// </summary>
        public int X { get; }

        /// <summary>
        /// Grid Y coordinate.
        /// </summary>
        public int Y { get; }

        /// <summary>
        /// Whether this triangle points upward (△).
        /// Determined by (X + Y) % 2 == 0.
        /// If false, triangle points downward (▽).
        /// </summary>
        public bool IsUpward { get; }

        #endregion

        #region Neighbor Accessors

        /// <summary>East neighbor (right diagonal).</summary>
        public CellBase East => GetNeighbor((int)TriangleDirection.East);

        /// <summary>West neighbor (left diagonal).</summary>
        public CellBase West => GetNeighbor((int)TriangleDirection.West);

        /// <summary>South neighbor (below) - only valid for upward triangles.</summary>
        public CellBase South => IsUpward ? GetNeighbor((int)TriangleDirection.South) : null;

        /// <summary>North neighbor (above) - only valid for downward triangles.</summary>
        public CellBase North => !IsUpward ? GetNeighbor((int)TriangleDirection.North) : null;

        #endregion

        #region Wall Accessors

        /// <summary>Whether there's a wall on the east edge.</summary>
        public bool HasEastWall => HasWall((int)TriangleDirection.East);

        /// <summary>Whether there's a wall on the west edge.</summary>
        public bool HasWestWall => HasWall((int)TriangleDirection.West);

        /// <summary>Whether there's a wall on the south edge (upward triangles only).</summary>
        public bool HasSouthWall => IsUpward && HasWall((int)TriangleDirection.South);

        /// <summary>Whether there's a wall on the north edge (downward triangles only).</summary>
        public bool HasNorthWall => !IsUpward && HasWall((int)TriangleDirection.North);

        #endregion

        #region Constructor

        /// <summary>
        /// Creates a new triangle cell at the specified grid coordinates.
        /// </summary>
        /// <param name="id">Unique cell identifier.</param>
        /// <param name="x">Grid X coordinate.</param>
        /// <param name="y">Grid Y coordinate.</param>
        public TriangleCell(int id, int x, int y) : base(id)
        {
            X = x;
            Y = y;
            IsUpward = (x + y) % 2 == 0;
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Gets the actual edge count for this triangle (always 3).
        /// Use this for iteration when you need the real edge count.
        /// </summary>
        public int GetActualEdgeCount() => 3;

        /// <summary>
        /// Gets available direction indices based on triangle orientation.
        /// </summary>
        /// <returns>Array of valid direction indices for this triangle.</returns>
        public int[] GetAvailableDirections()
        {
            if (IsUpward)
            {
                // Upward (△): East, West, South
                return new[] 
                { 
                    (int)TriangleDirection.East, 
                    (int)TriangleDirection.West, 
                    (int)TriangleDirection.South 
                };
            }
            else
            {
                // Downward (▽): East, West, North
                return new[] 
                { 
                    (int)TriangleDirection.East, 
                    (int)TriangleDirection.West, 
                    (int)TriangleDirection.North 
                };
            }
        }

        /// <summary>
        /// Gets the vertical direction for this triangle's orientation.
        /// </summary>
        /// <returns>South for upward triangles, North for downward triangles.</returns>
        public TriangleDirection GetVerticalDirection()
        {
            return IsUpward ? TriangleDirection.South : TriangleDirection.North;
        }

        #endregion
    }
}