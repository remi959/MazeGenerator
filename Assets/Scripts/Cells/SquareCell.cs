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