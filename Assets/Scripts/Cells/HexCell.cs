using Assets.Scripts.Core;
using Assets.Scripts.Shared.Enums;

namespace Assets.Scripts.Cells
{
    /// <summary>
    /// A cell with six edges for hexagonal grids.
    /// Uses axial coordinates (q, r) for positioning.
    /// 
    /// Pointy-top orientation:
    ///       N
    ///   NW /\ NE
    ///     |  |
    ///   SW \/ SE
    ///       S
    /// 
    /// NOTE: Direction helper methods (GetDirectionOffset, GetOpposite) have been
    /// moved to DirectionHelper class to centralize direction logic.
    /// </summary>
    public class HexCell : CellBase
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

        #region Neighbor Accessors

        /// <summary>North neighbor.</summary>
        public CellBase North => GetNeighbor((int)HexDirection.North);

        /// <summary>North-East neighbor.</summary>
        public CellBase NorthEast => GetNeighbor((int)HexDirection.NorthEast);

        /// <summary>South-East neighbor.</summary>
        public CellBase SouthEast => GetNeighbor((int)HexDirection.SouthEast);

        /// <summary>South neighbor.</summary>
        public CellBase South => GetNeighbor((int)HexDirection.South);

        /// <summary>South-West neighbor.</summary>
        public CellBase SouthWest => GetNeighbor((int)HexDirection.SouthWest);

        /// <summary>North-West neighbor.</summary>
        public CellBase NorthWest => GetNeighbor((int)HexDirection.NorthWest);

        #endregion

        #region Constructor

        /// <summary>
        /// Creates a new hexagonal cell at the specified axial coordinates.
        /// </summary>
        /// <param name="id">Unique cell identifier.</param>
        /// <param name="q">Axial Q coordinate (column).</param>
        /// <param name="r">Axial R coordinate (row).</param>
        public HexCell(int id, int q, int r) : base(id)
        {
            Q = q;
            R = r;
        }

        #endregion
    }
}