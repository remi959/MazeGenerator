using System.Collections.Generic;
using System.Linq;

namespace Assets.Scripts.Core
{
    /// <summary>
    /// Abstract base class for maze cells.
    /// Supports any number of connections/walls through a flexible edge system.
    /// </summary>
    public abstract class CellBase
    {
        #region Fields

        /// <summary>
        /// Stores connections to neighboring cells.
        /// Key: direction index, Value: connected cell (null if wall present)
        /// </summary>
        protected Dictionary<int, CellBase> links = new();

        #endregion

        #region Properties

        /// <summary>
        /// Unique identifier for this cell within the maze.
        /// </summary>
        public int Id { get; }

        /// <summary>
        /// Number of possible connections/walls for this cell type.
        /// </summary>
        public abstract int EdgeCount { get; }

        /// <summary>
        /// Used by algorithms to track visitation state.
        /// </summary>
        public bool Visited { get; set; }

        /// <summary>
        /// Reference to neighbors in each direction.
        /// Set by the topology during initialization.
        /// Neighbor exists != connected (walls can block).
        /// </summary>
        protected Dictionary<int, CellBase> neighbors = new();

        /// <summary>
        /// All neighboring cells (regardless of wall state).
        /// </summary>
        public IEnumerable<CellBase> Neighbors => neighbors.Values.Where(n => n != null);

        /// <summary>
        /// All cells this cell is linked to (no wall between).
        /// </summary>
        public IEnumerable<CellBase> Links => links.Values;

        #endregion

        #region Constructor

        protected CellBase(int id)
        {
            Id = id;
            Visited = false;
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Sets a neighbor in the specified direction.
        /// Called by topology during maze setup.
        /// </summary>
        /// <param name="direction">Direction index.</param>
        /// <param name="neighbor">The neighboring cell.</param>
        public void SetNeighbor(int direction, CellBase neighbor)
        {
            if (direction >= 0 && direction < EdgeCount) neighbors[direction] = neighbor;
        }

        /// <summary>
        /// Gets the neighbor in the specified direction.
        /// </summary>
        /// <param name="direction">Direction index.</param>
        /// <returns>Neighbor cell or null if none exists.</returns>
        public CellBase GetNeighbor(int direction) => neighbors.TryGetValue(direction, out var neighbor) ? neighbor : null;

        /// <summary>
        /// Creates a passage (removes wall) between this cell and another.
        /// Bidirectional - also links the other cell back to this one.
        /// </summary>
        /// <param name="other">Cell to link to.</param>
        public void Link(CellBase other)
        {
            if (other == null) return;

            // Find direction to other cell
            int? directionToOther = GetDirectionTo(other);
            int? directionToThis = other.GetDirectionTo(this);

            // Enforce symmetry: only create a passage if both cells agree they're neighbors.
            if (!directionToOther.HasValue || !directionToThis.HasValue) return;

            links[directionToOther.Value] = other;
            other.links[directionToThis.Value] = this;
        }

        /// <summary>
        /// Removes passage (adds wall) between this cell and another.
        /// </summary>
        /// <param name="other">Cell to unlink from.</param>
        public void Unlink(CellBase other)
        {
            if (other == null) return;

            int? directionToOther = GetDirectionTo(other);
            int? directionToThis = other.GetDirectionTo(this);

            if (directionToOther.HasValue) links.Remove(directionToOther.Value);
            if (directionToThis.HasValue) other.links.Remove(directionToThis.Value);
        }

        /// <summary>
        /// Checks if this cell is linked to another (passage exists).
        /// </summary>
        /// <param name="other">Cell to check.</param>
        /// <returns>True if linked (no wall between).</returns>
        public bool IsLinkedTo(CellBase other)
        {
            if (other == null) return false;
            int? directionToOther = GetDirectionTo(other);
            return directionToOther.HasValue && links.TryGetValue(directionToOther.Value, out var linked) && linked == other;
        }

        /// <summary>
        /// Checks if there's a wall in the specified direction.
        /// </summary>
        /// <param name="direction">Direction to check.</param>
        /// <returns>True if wall exists (not linked in that direction).</returns>
        public bool HasWall(int direction) => neighbors.ContainsKey(direction) && neighbors[direction] != null && !links.ContainsKey(direction);

        /// <summary>
        /// Checks if there's a border (edge of maze) in the specified direction.
        /// </summary>
        /// <param name="direction">Direction to check.</param>
        /// <returns>True if this is a border edge (no neighbor).</returns>
        public bool IsBorder(int direction) => !neighbors.ContainsKey(direction) || neighbors[direction] == null;

        /// <summary>
        /// Gets all unvisited neighboring cells.
        /// </summary>
        /// <returns>Enumerable of unvisited neighbors.</returns>
        public IEnumerable<CellBase> GetUnvisitedNeighbors() => Neighbors.Where(n => !n.Visited);

        /// <summary>
        /// Resets cell state for regeneration.
        /// </summary>
        public virtual void Reset()
        {
            links.Clear();
            Visited = false;
        }

        #endregion

        #region Protected Methods

        /// <summary>
        /// Finds which direction a neighbor is in.
        /// </summary>
        /// <param name="other">The neighbor to find.</param>
        /// <returns>Direction index or null if not a neighbor.</returns>
        protected int? GetDirectionTo(CellBase other)
        {
            foreach (var kvp in neighbors)
                if (kvp.Value == other) return kvp.Key;

            return null;
        }

        #endregion
    }
}