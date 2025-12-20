namespace Assets.Scripts.Shared.Enums
{
    /// <summary>
    /// Directions for square/rectangular cells.
    /// </summary>
    public enum SquareDirection
    {
        North = 0,
        East = 1,
        South = 2,
        West = 3
    }

    /// <summary>
    /// Directions for hexagonal cells (pointy-top orientation).
    /// </summary>
    public enum HexDirection
    {
        North = 0,
        NorthEast = 1,
        SouthEast = 2,
        South = 3,
        SouthWest = 4,
        NorthWest = 5
    }

    /// <summary>
    /// Directions for triangular cells.
    /// 
    /// Triangles alternate between pointing up (△) and down (▽):
    /// - Upward triangles use: East, West, South
    /// - Downward triangles use: East, West, North
    /// 
    /// Note: Each triangle only has 3 edges, but we need 4 direction
    /// constants because upward and downward triangles have different
    /// edge configurations.
    /// </summary>
    public enum TriangleDirection
    {
        /// <summary>Right edge - used by both orientations.</summary>
        East = 0,
        
        /// <summary>Left edge - used by both orientations.</summary>
        West = 1,
        
        /// <summary>Bottom edge - used by upward triangles (△) only.</summary>
        South = 2,
        
        /// <summary>Top edge - used by downward triangles (▽) only.</summary>
        North = 3
    }
}