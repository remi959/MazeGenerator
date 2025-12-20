using Assets.Scripts.Shared.Enums;

namespace Assets.Scripts.Shared.Helpers
{
    /// <summary>
    /// Utility class providing direction-related calculations for different cell types.
    /// Centralizes direction logic for reuse across topologies and other systems.
    /// </summary>
    public static class DirectionHelper
    {
        #region Square Direction Helpers

        /// <summary>
        /// Gets the opposite of a square direction.
        /// </summary>
        public static SquareDirection GetOpposite(SquareDirection direction)
        {
            return (SquareDirection)(((int)direction + 2) % 4);
        }

        /// <summary>
        /// Gets the grid offset for moving in a square direction.
        /// </summary>
        /// <returns>Tuple of (dx, dy) representing the coordinate offset.</returns>
        public static (int dx, int dy) GetOffset(SquareDirection direction)
        {
            return direction switch
            {
                SquareDirection.North => (0, 1),
                SquareDirection.East => (1, 0),
                SquareDirection.South => (0, -1),
                SquareDirection.West => (-1, 0),
                _ => (0, 0)
            };
        }

        /// <summary>
        /// Gets all square directions as an array.
        /// </summary>
        public static SquareDirection[] GetAllSquareDirections()
        {
            return new[]
            {
                SquareDirection.North,
                SquareDirection.East,
                SquareDirection.South,
                SquareDirection.West
            };
        }

        #endregion

        #region Hex Direction Helpers

        /// <summary>
        /// Gets the opposite of a hex direction.
        /// </summary>
        public static HexDirection GetOpposite(HexDirection direction)
        {
            return (HexDirection)(((int)direction + 3) % 6);
        }

        /// <summary>
        /// Gets the axial coordinate offset for moving in a hex direction.
        /// Uses pointy-top hex orientation.
        /// </summary>
        /// <returns>Tuple of (dq, dr) representing the axial coordinate offset.</returns>
        public static (int dq, int dr) GetOffset(HexDirection direction)
        {
            return direction switch
            {
                HexDirection.North => (0, -1),
                HexDirection.NorthEast => (1, -1),
                HexDirection.SouthEast => (1, 0),
                HexDirection.South => (0, 1),
                HexDirection.SouthWest => (-1, 1),
                HexDirection.NorthWest => (-1, 0),
                _ => (0, 0)
            };
        }

        /// <summary>
        /// Gets all hex directions as an array.
        /// </summary>
        public static HexDirection[] GetAllHexDirections()
        {
            return new[]
            {
                HexDirection.North,
                HexDirection.NorthEast,
                HexDirection.SouthEast,
                HexDirection.South,
                HexDirection.SouthWest,
                HexDirection.NorthWest
            };
        }

        #endregion

        #region Triangle Direction Helpers

        /// <summary>
        /// Gets the opposite of a triangle direction.
        /// Note: Only East↔West are true opposites.
        /// North and South don't have opposites in the same cell.
        /// </summary>
        public static TriangleDirection GetOpposite(TriangleDirection direction)
        {
            return direction switch
            {
                TriangleDirection.East => TriangleDirection.West,
                TriangleDirection.West => TriangleDirection.East,
                // North and South connect to cells with the opposite vertical direction
                TriangleDirection.North => TriangleDirection.South,
                TriangleDirection.South => TriangleDirection.North,
                _ => direction
            };
        }

        /// <summary>
        /// Gets the grid offset for moving in a triangle direction.
        /// </summary>
        /// <param name="direction">The direction to get offset for.</param>
        /// <param name="isUpward">Whether the source triangle is upward-pointing.</param>
        /// <returns>Tuple of (dx, dy) representing the coordinate offset.</returns>
        public static (int dx, int dy) GetOffset(TriangleDirection direction, bool isUpward)
        {
            return direction switch
            {
                TriangleDirection.East => (1, 0),
                TriangleDirection.West => (-1, 0),
                TriangleDirection.South => isUpward ? (0, -1) : (0, 0), // Only valid for upward
                TriangleDirection.North => !isUpward ? (0, 1) : (0, 0), // Only valid for downward
                _ => (0, 0)
            };
        }

        /// <summary>
        /// Gets the valid directions for a triangle based on its orientation.
        /// </summary>
        /// <param name="isUpward">Whether the triangle is upward-pointing.</param>
        /// <returns>Array of valid directions for this orientation.</returns>
        public static TriangleDirection[] GetTriangleDirections(bool isUpward)
        {
            if (isUpward)
            {
                return new[]
                {
                    TriangleDirection.East,
                    TriangleDirection.West,
                    TriangleDirection.South
                };
            }
            else
            {
                return new[]
                {
                    TriangleDirection.East,
                    TriangleDirection.West,
                    TriangleDirection.North
                };
            }
        }

        #endregion

        #region General Helpers

        /// <summary>
        /// Gets the number of directions (edges) for a given topology type.
        /// </summary>
        public static int GetDirectionCount(TopologyType topologyType)
        {
            return topologyType switch
            {
                TopologyType.Rectangular => 4,
                TopologyType.Hexagonal => 6,
                TopologyType.Triangular => 3,
                _ => 4
            };
        }

        #endregion
    }
}