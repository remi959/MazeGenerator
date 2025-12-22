using System.Collections.Generic;
using Assets.Scripts.Data;
using Assets.Scripts.Shared.Enums;
using Assets.Scripts.Shared.Interfaces;
using UnityEngine;

namespace Assets.Scripts.Core
{
    /// <summary>
    /// Abstract base class for maze topologies.
    /// Provides common implementation for cell management and geometry retrieval.
    /// </summary>
    public abstract class TopologyBase : IMazeTopology
    {
        #region Fields

        /// <summary>
        /// All cells in the topology, stored for fast iteration and random access by ID.
        /// </summary>
        protected List<CellBase> allCells;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public int CellCount => allCells?.Count ?? 0;

        /// <inheritdoc/>
        public IEnumerable<CellBase> Cells => allCells;

        /// <inheritdoc/>
        public abstract TopologyType Type { get; }

        #endregion

        #region IMazeTopology Implementation - Cell Management

        /// <summary>
        /// Initializes the topology with the given settings.
        /// Creates cells and establishes neighbor relationships.
        /// 
        /// Implementation pattern:
        /// 1. Store width/height
        /// 2. Call InitializeCellList(expectedCount)
        /// 3. Create all cells
        /// 4. Configure neighbor relationships
        /// </summary>
        public abstract void Initialize(MazeSettings settings);

        public CellBase GetCell(int id)
        {
            if (id < 0 || allCells == null || id >= allCells.Count) return null;
            return allCells[id];
        }

        public CellBase GetRandomCell(System.Random random)
        {
            if (allCells == null || allCells.Count == 0) return null;
            return allCells[random.Next(allCells.Count)];
        }

        public void Reset()
        {
            if (allCells == null) return;
            foreach (var cell in allCells) cell.Reset();
        }

        #endregion

        #region IMazeGeometry Implementation - Rendering Instructions

        /// <summary>
        /// Returns the spatial bounds of the entire maze.
        /// Used by visualizers for centering, scaling, and calculating texture sizes.
        /// </summary>
        public abstract Bounds GetBounds();

        /// <summary>
        /// Returns all wall segments as 2D lines.
        /// Used by VectorVisualizer and TextureVisualizer.
        /// </summary>
        public abstract IEnumerable<WallSegment> GetWallSegments();

        /// <summary>
        /// Returns all floor polygons as 3D shapes.
        /// Used by IsometricVisualizer.
        /// Number of vertices per polygon:
        /// - Square cells: 4 vertices
        /// - Hexagonal cells: 6 vertices
        /// - Triangular cells: 3 vertices
        /// </summary>
        public abstract IEnumerable<FloorPolygon> GetFloorPolygons();

        /// <summary>
        /// Returns all wall quads as 3D faces.
        /// Used by IsometricVisualizer.
        /// 
        /// Each quad represents one wall face with 4 vertices.
        /// Vertices should be ordered: BottomLeft, BottomRight, TopRight, TopLeft.
        /// </summary>
        public abstract IEnumerable<WallQuad> GetWallQuads(float wallHeight);

        #endregion

        #region Protected Helper Methods - Cell Management

        /// <summary>
        /// Initializes the internal cell list with the expected capacity.
        /// Call this at the beginning of Initialize() in derived classes.
        /// </summary>
        /// <param name="expectedCount">Expected total number of cells.</param>
        protected void InitializeCellList(int expectedCount) => allCells = new List<CellBase>(expectedCount);

        protected void AddCell(CellBase cell) => allCells?.Add(cell);

        #endregion
    }
}