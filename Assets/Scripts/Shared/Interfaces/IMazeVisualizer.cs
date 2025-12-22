namespace Assets.Scripts.Shared.Interfaces
{
    /// <summary>
    /// Interface for maze visualization implementations.
    /// </summary>
    public interface IMazeVisualizer
    {
        /// <summary>
        /// Visualizes the given maze topology.
        /// </summary>
        /// <param name="topology">The maze topology to visualize.</param>
        void Visualize(IMazeTopology topology);

        /// <summary>
        /// Clears any existing visualization.
        /// </summary>
        void Clear();

        /// <summary>
        /// Whether the visualizer supports the given topology type.
        /// </summary>
        /// <param name="topology">The topology to check.</param>
        /// <returns>True if this visualizer can render the topology.</returns>
        bool SupportsTopology(IMazeTopology topology);
    }
}