using System.Collections.Generic;
using Assets.Scripts.Cells;
using Assets.Scripts.Core;
using Assets.Scripts.Data;
using Assets.Scripts.Shared.Enums;
using Assets.Scripts.Shared.Helpers;
using Assets.Scripts.Shared.Interfaces;
using UnityEngine;

namespace Assets.Scripts.Topologies
{
    /// <summary>
    /// Triangular topology using alternating up/down triangles.
    /// 
    /// COORDINATE CONVENTION:
    /// - Grid (x, y) is mapped onto Unity's XZ plane (x -> world X, y -> world Z).
    /// - For this topology, y increases "up" in maze space (positive Z).
    ///   (This differs from the hex topology, which treats row as increasing downward.)
    ///
    /// LAYOUT:
    /// Triangles alternate between pointing up and down.
    /// Orientation determined by (x + y) % 2:
    /// - Even = Upward
    /// - Odd = Downward
    /// 
    /// UPWARD TRIANGLE:
    ///        v2 
    ///       /  \
    ///      /    \
    ///     v0----v1
    ///   (left) (right)
    /// 
    /// DOWNWARD TRIANGLE:
    ///     v0----v1
    ///      \    /
    ///       \  /
    ///        v2 
    /// 
    /// DIRECTIONS:
    /// - East (0): Right edge - shares edge with x+1 neighbor
    /// - West (1): Left edge - shares edge with x-1 neighbor  
    /// - South (2): Bottom/base edge - upward triangles only, shares with y-1 neighbor
    /// - North (3): Top/base edge - downward triangles only, shares with y+1 neighbor
    /// </summary>
    public class TriangularTopology : TopologyBase
    {
        #region Fields

        private TriangleCell[,] grid;
        private int width;
        private int height;
        private readonly float cellSize = 1f;

        // Triangle dimensions
        private float triHeight;  // sqrt(3)/2 * cellSize
        private float halfSide;   // cellSize / 2

        #endregion

        #region Properties

        public override TopologyType Type => TopologyType.Triangular;
        public int Width => width;
        public int Height => height;

        #endregion

        #region IMazeTopology Implementation

        public override void Initialize(MazeSettings settings)
        {
            width = settings.Width;
            height = settings.Height;

            // Precompute dimensions
            triHeight = cellSize * MathConstants.HalfSqrt3;
            halfSide = cellSize / 2f;

            grid = new TriangleCell[width, height];
            InitializeCellList(width * height);

            CreateCells();
            ConfigureNeighbors();
        }

        public TriangleCell GetCellAt(int x, int y)
        {
            if (!IsInBounds(x, y)) return null;
            return grid[x, y];
        }

        #endregion

        #region IMazeGeometry Implementation

        public override Bounds GetBounds()
        {
            // Calculate total maze dimensions
            // Width: Each triangle takes halfSide horizontally, plus one extra halfSide
            // Height: Each row takes triHeight
            float mazeWidth = (width + 1) * halfSide;
            float mazeHeight = height * triHeight;

            Vector3 center = new Vector3(mazeWidth / 2f, 0, mazeHeight / 2f);
            Vector3 size = new Vector3(mazeWidth, 0, mazeHeight);
            return new Bounds(center, size);
        }

        public override IEnumerable<WallSegment> GetWallSegments()
        {
            var segments = new List<WallSegment>();
            var drawnEdges = new HashSet<long>();

            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    var cell = GetCellAt(x, y);
                    if (cell == null) continue;

                    Vector2[] verts = GetTriangleVertices2D(cell);

                    if (cell.IsUpward)
                    {
                        // Upward triangle edges:
                        // West: v0 to v2 (left bottom to top)
                        // East: v2 to v1 (top to right bottom)
                        // South: v0 to v1 (bottom edge)

                        // West wall
                        if (ShouldDrawWall(cell, (int)TriangleDirection.West))
                            TryAddEdge(segments, drawnEdges, verts[0], verts[2]);
                        // East wall
                        if (ShouldDrawWall(cell, (int)TriangleDirection.East))
                            TryAddEdge(segments, drawnEdges, verts[2], verts[1]);
                        // South wall
                        if (ShouldDrawWall(cell, (int)TriangleDirection.South))
                            TryAddEdge(segments, drawnEdges, verts[0], verts[1]);
                    }
                    else
                    {
                        // Downward triangle edges:
                        // West: v2 to v0 (bottom to left top)
                        // East: v1 to v2 (right top to bottom)
                        // North: v0 to v1 (top edge)

                        // West wall
                        if (ShouldDrawWall(cell, (int)TriangleDirection.West))
                            TryAddEdge(segments, drawnEdges, verts[2], verts[0]);
                        // East wall
                        if (ShouldDrawWall(cell, (int)TriangleDirection.East))
                            TryAddEdge(segments, drawnEdges, verts[1], verts[2]);
                        // North wall
                        if (ShouldDrawWall(cell, (int)TriangleDirection.North))
                            TryAddEdge(segments, drawnEdges, verts[0], verts[1]);
                    }
                }

            return segments;
        }

        public override IEnumerable<FloorPolygon> GetFloorPolygons()
        {
            var polygons = new List<FloorPolygon>();

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    var cell = GetCellAt(x, y);
                    if (cell == null) continue;

                    Vector3[] verts = GetTriangleVertices3D(cell);
                    polygons.Add(new FloorPolygon(cell.Id, verts));
                }
            }

            return polygons;
        }

        public override IEnumerable<WallQuad> GetWallQuads(float wallHeight)
        {
            var quads = new List<WallQuad>();
            var drawnEdges = new HashSet<long>();

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    var cell = GetCellAt(x, y);
                    if (cell == null) continue;

                    Vector3[] verts = GetTriangleVertices3D(cell);

                    if (cell.IsUpward)
                    {
                        if (ShouldDrawWall(cell, (int)TriangleDirection.West))
                            TryAddWallQuad(quads, drawnEdges, verts[0], verts[2], wallHeight);

                        if (ShouldDrawWall(cell, (int)TriangleDirection.East))
                            TryAddWallQuad(quads, drawnEdges, verts[2], verts[1], wallHeight);

                        if (ShouldDrawWall(cell, (int)TriangleDirection.South))
                            TryAddWallQuad(quads, drawnEdges, verts[0], verts[1], wallHeight);
                    }
                    else
                    {
                        if (ShouldDrawWall(cell, (int)TriangleDirection.West))
                            TryAddWallQuad(quads, drawnEdges, verts[2], verts[0], wallHeight);

                        if (ShouldDrawWall(cell, (int)TriangleDirection.East))
                            TryAddWallQuad(quads, drawnEdges, verts[1], verts[2], wallHeight);

                        if (ShouldDrawWall(cell, (int)TriangleDirection.North))
                            TryAddWallQuad(quads, drawnEdges, verts[0], verts[1], wallHeight);
                    }
                }
            }

            return quads;
        }

        #endregion

        #region Private Methods - Geometry

        private Vector2[] GetTriangleVertices2D(TriangleCell cell)
        {
            float baseX = cell.X * halfSide;
            float baseZ = cell.Y * triHeight;

            if (cell.IsUpward)
            {
                // v0: left bottom, v1: right bottom, v2: top
                return new Vector2[]
                {
                    new(baseX, baseZ),
                    new(baseX + cellSize, baseZ),
                    new(baseX + halfSide, baseZ + triHeight)
                };
            }
            else
            {
                // v0: left top, v1: right top, v2: bottom
                return new Vector2[]
                {
                    new(baseX, baseZ + triHeight),
                    new(baseX + cellSize, baseZ + triHeight),
                    new(baseX + halfSide, baseZ)
                };
            }
        }

        private Vector3[] GetTriangleVertices3D(TriangleCell cell)
        {
            float baseX = cell.X * halfSide;
            float baseZ = cell.Y * triHeight;

            if (cell.IsUpward)
            {
                return new Vector3[]
                {
                    new(baseX, 0, baseZ),
                    new(baseX + cellSize, 0, baseZ),
                    new(baseX + halfSide, 0, baseZ + triHeight)
                };
            }
            else
            {
                return new Vector3[]
                {
                    new(baseX, 0, baseZ + triHeight),
                    new(baseX + cellSize, 0, baseZ + triHeight),
                    new(baseX + halfSide, 0, baseZ)
                };
            }
        }

        private bool ShouldDrawWall(TriangleCell cell, int direction) => cell.IsBorder(direction) || cell.HasWall(direction);

        private void TryAddEdge(List<WallSegment> segments, HashSet<long> drawn, Vector2 p1, Vector2 p2)
        {
            long key = CreateEdgeKey(p1, p2);
            if (!drawn.Contains(key))
            {
                drawn.Add(key);
                segments.Add(new WallSegment(p1, p2));
            }
        }

        private void TryAddWallQuad(List<WallQuad> quads, HashSet<long> drawn, Vector3 p1, Vector3 p2, float h)
        {
            long key = CreateEdgeKey(new Vector2(p1.x, p1.z), new Vector2(p2.x, p2.z));
            if (!drawn.Contains(key))
            {
                drawn.Add(key);
                quads.Add(new WallQuad(p1, p2, p2 + Vector3.up * h, p1 + Vector3.up * h));
            }
        }

        /// <summary>
        /// Creates a canonical edge key using bit packing instead of string concatenation.
        /// This avoids string allocations in hot paths.
        /// Points are normalized to always order by x first, then y.
        /// </summary>
        private long CreateEdgeKey(Vector2 p1, Vector2 p2)
        {
            // Scale to integer space (1000x precision)
            int x1 = Mathf.RoundToInt(p1.x * 1000);
            int y1 = Mathf.RoundToInt(p1.y * 1000);
            int x2 = Mathf.RoundToInt(p2.x * 1000);
            int y2 = Mathf.RoundToInt(p2.y * 1000);

            // Normalize order for canonical key
            int ax, ay, bx, by;
            if (x1 < x2 || (x1 == x2 && y1 < y2))
            {
                ax = x1; ay = y1; bx = x2; by = y2;
            }
            else
            {
                ax = x2; ay = y2; bx = x1; by = y1;
            }

            // Pack into a single long (16 bits per coordinate, fits 0..65535)
            // Shift to positive range since coordinates might be negative
            const int offset = 32768;
            return ((long)(ax + offset) << 48) |
                   ((long)(ay + offset) << 32) |
                   ((long)(bx + offset) << 16) |
                   (long)(by + offset);
        }

        #endregion

        #region Private Methods - Setup

        private void CreateCells()
        {
            int id = 0;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    var cell = new TriangleCell(id++, x, y);
                    grid[x, y] = cell;
                    AddCell(cell);
                }
            }
        }

        private void ConfigureNeighbors()
        {
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    var cell = grid[x, y];

                    // East neighbor (x+1, same y)
                    if (IsInBounds(x + 1, y))
                        cell.SetNeighbor((int)TriangleDirection.East, grid[x + 1, y]);

                    // West neighbor (x-1, same y)
                    if (IsInBounds(x - 1, y))
                        cell.SetNeighbor((int)TriangleDirection.West, grid[x - 1, y]);

                    // Vertical neighbor depends on orientation
                    if (cell.IsUpward)
                    {
                        // Upward triangles have South neighbor at (x, y-1) if that's a downward triangle
                        if (IsInBounds(x, y - 1))
                            cell.SetNeighbor((int)TriangleDirection.South, grid[x, y - 1]);
                    }
                    else
                    {
                        // Downward triangles have North neighbor at (x, y+1) if that's an upward triangle
                        if (IsInBounds(x, y + 1))
                            cell.SetNeighbor((int)TriangleDirection.North, grid[x, y + 1]);
                    }
                }
            }
        }

        private bool IsInBounds(int x, int y) => x >= 0 && x < width && y >= 0 && y < height;

        #endregion
    }
}