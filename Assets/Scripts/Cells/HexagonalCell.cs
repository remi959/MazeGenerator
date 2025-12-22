using Assets.Scripts.Core;
using Assets.Scripts.Shared.Enums;

namespace Assets.Scripts.Cells
{
    /// <summary>
    /// A cell with six edges for hexagonal grids.
    /// Uses axial coordinates (q, r) for positioning.
    /// 
    /// Orientation:
    ///       N
    ///   NW / \ NE
    ///     |  |
    ///  SW \ /  SE
    ///      S
    /// 
    /// </summary>
    public class HexagonalCell : CellBase
    {
        #region Properties

        /// <summary>
        /// Number of edges (always 6 for hexagonal cells).
        /// </summary>
        public override int EdgeCount => 6;

        /// <summary>
        /// Axial Q coordinate (column).
        /// </summary>
        public int Q { get; }

        /// <summary>
        /// Axial R coordinate (row).
        /// </summary>
        public int R { get; }

        #endregion

        #region Constructor

        /// <summary>
        /// Creates a new hexagonal cell at the specified axial coordinates.
        /// </summary>
        /// <param name="id">Unique cell identifier.</param>
        /// <param name="q">Axial Q coordinate (column).</param>
        /// <param name="r">Axial R coordinate (row).</param>
        public HexagonalCell(int id, int q, int r) : base(id)
        {
            Q = q;
            R = r;
        }

        #endregion
    }
}