namespace Assets.Scripts.Shared.Enums
{
    /// <summary>
    /// Identifies the topology type for maze generation.
    /// </summary>
    public enum TopologyType
    {
        /// <summary>
        /// Standard rectangular grid of square cells.
        /// Each cell has 4 neighbors (N, E, S, W).
        /// </summary>
        Rectangular,

        /// <summary>
        /// Hexagonal grid with pointy-top orientation.
        /// Each cell has 6 neighbors.
        /// Uses axial coordinates (q, r).
        /// </summary>
        Hexagonal,

        /// <summary>
        /// Triangular grid with alternating up/down triangles.
        /// Each cell has 3 neighbors.
        /// Upward triangles: E, W, S
        /// Downward triangles: E, W, N
        /// </summary>
        Triangular,

        /// <summary>
        /// Reserved for future use - masked/custom cell layouts.
        /// </summary>
        Masked
    }
}