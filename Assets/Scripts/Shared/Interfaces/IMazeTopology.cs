using System.Collections.Generic;
using Assets.Scripts.Core;
using Assets.Scripts.Data;
using Assets.Scripts.Shared.Enums;

namespace Assets.Scripts.Shared.Interfaces
{
    /// <summary>
    /// Defines the topology (structure) of a maze.
    /// Responsible for cell arrangement, neighbor relationships, and geometry.c.
    /// </summary>
    public interface IMazeTopology : IMazeGeometry
    {
        #region Properties

        /// <summary>
        /// Total number of cells in this topology.
        /// </summary>
        int CellCount { get; }

        /// <summary>
        /// All cells in the maze.
        /// </summary>
        IEnumerable<CellBase> Cells { get; }

        /// <summary>
        /// Type identifier for this topology.
        /// </summary>
        TopologyType Type { get; }

        #endregion

        #region Methods

        /// <summary>
        /// Initializes the topology with the given settings.
        /// Creates cells and establishes neighbor relationships.
        /// </summary>
        void Initialize(MazeSettings settings);

        /// <summary>
        /// Gets a cell by its unique identifier.
        /// </summary>
        CellBase GetCell(int id);

        /// <summary>
        /// Gets a random cell from the topology.
        /// </summary>
        CellBase GetRandomCell(System.Random random);

        /// <summary>
        /// Resets all cells to initial state (walls up, unvisited).
        /// </summary>
        void Reset();

        #endregion
    }
}