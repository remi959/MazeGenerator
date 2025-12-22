using Assets.Scripts.Core;
using Assets.Scripts.Shared.Enums;

namespace Assets.Scripts.Cells
{
    /// <summary>
    /// A cell with three edges for triangular grids.
    /// Triangles alternate between pointing up and pointing down.
    /// 
    /// Upward triangle:            Downward triangle:
    ///        /\                          N
    ///     W /  \  E                    \----/
    ///      /____\                    W  \  /  E
    ///        S                           \/
    /// 
    /// Directions:
    /// - East (0): Right edge - both orientations
    /// - West (1): Left edge - both orientations  
    /// - South (2): Bottom edge - upward triangles only
    /// - North (3): Top edge - downward triangles only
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
    }
}