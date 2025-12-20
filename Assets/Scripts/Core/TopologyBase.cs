using System.Collections.Generic;
using Assets.Scripts.Data;
using Assets.Scripts.Shared.Enums;
using Assets.Scripts.Shared.Interfaces;
using UnityEngine;

namespace Assets.Scripts.Core
{
    /// <summary>
    /// Abstract base class for maze topologies.
    /// Provides common implementation for cell management and implements the
    /// topology-agnostic geometry system.
    /// 
    /// TOPOLOGY-AGNOSTIC ARCHITECTURE:
    /// Topologies now provide generic geometry (walls, floors, quads) that ANY
    /// visualizer can render. This eliminates the need for topology-specific
    /// code in visualizers!
    /// 
    /// Derived classes must implement:
    /// - Type property (TopologyType enum)
    /// - Initialize(MazeSettings) - Create cells and configure neighbors
    /// - GetBounds() - Return the spatial bounds of the maze
    /// - GetWallSegments() - Return 2D wall lines for Vector/Texture rendering
    /// - GetFloorPolygons() - Return 3D floor shapes for Isometric/Mesh3D rendering
    /// - GetWallQuads(float) - Return 3D wall quads for Isometric/Mesh3D rendering
    /// 
    /// BENEFITS:
    /// - Add new topology → Works with ALL visualizers automatically
    /// - Add new visualizer → Works with ALL topologies automatically
    /// - No topology-specific code in visualizers
    /// - Clean separation of concerns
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

        /// <inheritdoc/>
        public CellBase GetCell(int id)
        {
            if (id < 0 || allCells == null || id >= allCells.Count) return null;
            return allCells[id];
        }

        /// <inheritdoc/>
        public CellBase GetRandomCell(System.Random random)
        {
            if (allCells == null || allCells.Count == 0) return null;
            return allCells[random.Next(allCells.Count)];
        }

        /// <inheritdoc/>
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
        /// 
        /// Implementation example:
        /// return new Bounds(
        ///     center: new Vector3(width/2, 0, height/2),
        ///     size: new Vector3(width, 0, height)
        /// );
        /// </summary>
        public abstract Bounds GetBounds();

        /// <summary>
        /// Returns all wall segments as 2D lines.
        /// Used by VectorVisualizer and TextureVisualizer.
        /// 
        /// Each segment is a line from Start to End point.
        /// Include both border walls and internal walls.
        /// 
        /// Implementation pattern:
        /// 1. Iterate through all cells
        /// 2. For each direction with a wall or border
        /// 3. Calculate the two endpoints of that wall
        /// 4. Yield return new WallSegment(start, end)
        /// 
        /// Example:
        /// foreach (var cell in Cells)
        /// {
        ///     if (cell.HasWall(Direction.East))
        ///     {
        ///         Vector2 start = CalculatePosition(cell, Direction.East, VertexIndex.Start);
        ///         Vector2 end = CalculatePosition(cell, Direction.East, VertexIndex.End);
        ///         yield return new WallSegment(start, end);
        ///     }
        /// }
        /// </summary>
        public abstract IEnumerable<WallSegment> GetWallSegments();

        /// <summary>
        /// Returns all floor polygons as 3D shapes.
        /// Used by IsometricVisualizer and Mesh3DVisualizer.
        /// 
        /// Each polygon represents one cell's floor.
        /// Vertices should be in counter-clockwise order for proper normals.
        /// 
        /// Number of vertices per polygon:
        /// - Square cells: 4 vertices
        /// - Hexagonal cells: 6 vertices
        /// - Triangular cells: 3 vertices
        /// 
        /// Implementation pattern:
        /// foreach (var cell in Cells)
        /// {
        ///     Vector3[] vertices = CalculateFloorVertices(cell);
        ///     yield return new FloorPolygon(vertices);
        /// }
        /// </summary>
        public abstract IEnumerable<FloorPolygon> GetFloorPolygons();

        /// <summary>
        /// Returns all wall quads as 3D faces.
        /// Used by IsometricVisualizer and Mesh3DVisualizer.
        /// 
        /// Each quad represents one wall face with 4 vertices.
        /// Vertices should be ordered: BottomLeft, BottomRight, TopRight, TopLeft.
        /// 
        /// Implementation pattern:
        /// foreach (var cell in Cells)
        /// {
        ///     foreach (var direction in cell.Directions)
        ///     {
        ///         if (cell.HasWall(direction) || cell.IsBorder(direction))
        ///         {
        ///             Vector3 bottomLeft = CalculatePosition(...);
        ///             Vector3 bottomRight = CalculatePosition(...);
        ///             Vector3 topRight = bottomRight + Vector3.up * wallHeight;
        ///             Vector3 topLeft = bottomLeft + Vector3.up * wallHeight;
        ///             yield return new WallQuad(bottomLeft, bottomRight, topRight, topLeft);
        ///         }
        ///     }
        /// }
        /// </summary>
        /// <param name="wallHeight">Height of walls in world units</param>
        public abstract IEnumerable<WallQuad> GetWallQuads(float wallHeight);

        #endregion

        #region Protected Helper Methods - Cell Management

        /// <summary>
        /// Initializes the internal cell list with the expected capacity.
        /// Call this at the beginning of Initialize() in derived classes.
        /// 
        /// Usage:
        /// public override void Initialize(MazeSettings settings)
        /// {
        ///     width = settings.Width;
        ///     height = settings.Height;
        ///     InitializeCellList(width * height);  // ← Call this first
        ///     // Then create cells...
        /// }
        /// </summary>
        /// <param name="expectedCount">Expected total number of cells.</param>
        protected void InitializeCellList(int expectedCount)
        {
            allCells = new List<CellBase>(expectedCount);
        }

        /// <summary>
        /// Adds a cell to the topology's cell collection.
        /// Call this for each cell created during Initialize().
        /// 
        /// Usage:
        /// var cell = new SquareCell(id++, x, y);
        /// AddCell(cell);  // ← Add to internal list
        /// </summary>
        /// <param name="cell">The cell to add.</param>
        protected void AddCell(CellBase cell)
        {
            allCells?.Add(cell);
        }

        /// <summary>
        /// Clears all cells from the topology.
        /// Useful when reinitializing or cleaning up.
        /// </summary>
        protected void ClearCells()
        {
            allCells?.Clear();
        }

        #endregion

        #region Documentation - Implementation Guide

        /*
         * IMPLEMENTATION GUIDE FOR DERIVED CLASSES:
         * 
         * 1. CELL STRUCTURE:
         *    - Create a cell class (e.g., SquareCell, HexCell, TriangleCell)
         *    - Inherit from CellBase
         *    - Define EdgeCount (4 for squares, 6 for hexes, 3 for triangles)
         * 
         * 2. INITIALIZE METHOD:
         *    public override void Initialize(MazeSettings settings)
         *    {
         *        // Store dimensions
         *        width = settings.Width;
         *        height = settings.Height;
         *        
         *        // Initialize cell list
         *        InitializeCellList(width * height);
         *        
         *        // Create cells
         *        for (int i = 0; i < totalCells; i++)
         *        {
         *            var cell = new MyCell(i, ...);
         *            AddCell(cell);
         *        }
         *        
         *        // Configure neighbors
         *        ConfigureNeighbors();
         *    }
         * 
         * 3. GEOMETRY METHODS:
         *    - Calculate positions based on your cell shape
         *    - For squares: simple grid math
         *    - For hexes: axial coordinates + trigonometry
         *    - For triangles: offset coordinates + rotation
         * 
         * 4. TESTING:
         *    - Verify GetWallSegments() returns correct count
         *    - Verify GetFloorPolygons() has one per cell
         *    - Verify GetWallQuads() matches walls
         *    - Test with ALL visualizers
         * 
         * 5. EXAMPLE TOPOLOGY IMPLEMENTATIONS:
         *    - See: RectangularTopology.cs
         *    - See: HexagonalTopology.cs
         *    - See: TriangularTopology.cs
         */

        #endregion
    }
}