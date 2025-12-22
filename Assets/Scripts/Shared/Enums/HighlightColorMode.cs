namespace Assets.Scripts.Shared.Enums
{
    /// <summary>
    /// Defines how cells are colored during step-by-step maze generation visualization.
    /// Each mode provides a different visual style for tracking the algorithm's progress.
    /// </summary>
    public enum HighlightColorMode
    {
        /// <summary>
        /// Single solid color with fading trail.
        /// Newest cell is bright green, older cells fade to lighter green.
        /// </summary>
        Solid,

        /// <summary>
        /// Rainbow spectrum based on visit order.
        /// Colors cycle through the full hue range (red→orange→yellow→green→cyan→blue→purple).
        /// </summary>
        Rainbow,

        /// <summary>
        /// Heat map from cool (blue) to hot (red).
        /// Oldest cells are blue, newest cells are red/orange.
        /// </summary>
        Heat,

        /// <summary>
        /// Ocean theme from deep blue to seafoam green.
        /// Creates a calming water-like gradient effect.
        /// </summary>
        Ocean,

        /// <summary>
        /// Purple to pink gradient.
        /// Oldest cells are deep purple, newest cells are bright magenta.
        /// </summary>
        Neon,

        /// <summary>
        /// Grayscale from dark to light.
        /// Oldest cells are dark gray, newest cells are bright white.
        /// </summary>
        Grayscale
    }
}
