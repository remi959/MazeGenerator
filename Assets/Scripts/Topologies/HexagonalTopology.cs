using System.Collections.Generic;
using System.Linq;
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
    /// Hexagonal topology using pointy-top hexagons.
    /// 
    /// COORDINATE SYSTEM (IMPORTANT):
    /// This topology uses an "odd-r" offset grid for creation (col,row) and stores cells in axial
    /// coordinates (q,r).
    /// - col increases to the right
    /// - row increases downward (row 0 is the top row)
    /// - In geometry output:
    ///   - Vector2 uses (x, y) where +y points DOWN (because it is derived from row)
    ///   - 3D uses Unity's XZ plane: Vector2.y maps to world Z
    ///   - Therefore, +Z also points DOWN for this topology
    ///
    /// VERTEX LAYOUT (pointy-top, with +y DOWN):
    ///          3
    ///        /   \
    ///       4     2
    ///       |     |
    ///       5     1
    ///        \   /
    ///          0
    ///
    /// Vertex offsets are generated from these angles (degrees): 90, 30, -30, -90, -150, 150.
    /// Because our local 2D +y points DOWN, those angles map visually as:
    /// - v0: down
    /// - v1: down-right
    /// - v2: up-right
    /// - v3: up
    /// - v4: up-left
    /// - v5: down-left
    ///
    /// DIRECTION → EDGE MAPPING:
    /// `HexDirection` comes from DirectionHelper axial offsets:
    /// - North:     (0, -1)  => up
    /// - NorthEast: (1, -1)  => up-right
    /// - SouthEast: (1,  0)  => down-right
    /// - South:     (0,  1)  => down
    /// - SouthWest: (-1, 1)  => down-left
    /// - NorthWest: (-1, 0)  => up-left
    ///
    /// We render walls on the edge adjacent to that direction using GetEdgeStartVertex().
    /// For direction d we draw edge (vStart[d] -> vStart[d]+1).
    /// </summary>
    public class HexagonalTopology : TopologyBase
    {
        #region Fields

        private Dictionary<(int q, int r), HexCell> grid;
        private int width;
        private int height;
        private float cellSize = 1f;

        // Precomputed vertex offsets for a unit hex
        private Vector2[] vertexOffsets;

        #endregion

        #region Properties

        public override TopologyType Type => TopologyType.Hexagonal;
        public int Width => width;
        public int Height => height;

        #endregion

        #region IMazeTopology Implementation

        public override void Initialize(MazeSettings settings)
        {
            width = settings.Width;
            height = settings.Height;

            // Precompute vertex positions
            ComputeVertexOffsets();

            grid = new Dictionary<(int, int), HexCell>();
            InitializeCellList(width * height);

            CreateCells();
            ConfigureNeighbors();

            Debug.Log($"[HexTopology] Created {CellCount} cells, grid has {grid.Count} entries");
        }

        public HexCell GetCellAt(int q, int r) => grid.TryGetValue((q, r), out var cell) ? cell : null;

        #endregion

        #region IMazeGeometry Implementation

        public override Bounds GetBounds()
        {
            if (grid.Count == 0) return new Bounds();

            float minX = float.MaxValue, maxX = float.MinValue;
            float minZ = float.MaxValue, maxZ = float.MinValue;

            foreach (var cell in allCells.Cast<HexCell>())
            {
                Vector2 center = GetHexCenter(cell);

                // Account for all vertices
                for (int i = 0; i < 6; i++)
                {
                    float vx = center.x + vertexOffsets[i].x;
                    float vz = center.y + vertexOffsets[i].y;

                    minX = Mathf.Min(minX, vx);
                    maxX = Mathf.Max(maxX, vx);
                    minZ = Mathf.Min(minZ, vz);
                    maxZ = Mathf.Max(maxZ, vz);
                }
            }

            Vector3 c = new Vector3((minX + maxX) / 2f, 0, (minZ + maxZ) / 2f);
            Vector3 s = new Vector3(maxX - minX, 0, maxZ - minZ);
            return new Bounds(c, s);
        }

        public override IEnumerable<WallSegment> GetWallSegments()
        {
            var segments = new List<WallSegment>();

            foreach (var cell in allCells.Cast<HexCell>())
            {
                Vector2 center = GetHexCenter(cell);

                for (int dir = 0; dir < 6; dir++)
                {
                    var neighbor = cell.GetNeighbor(dir);

                    // Draw a wall if it's a border OR there is no passage to that neighbor
                    bool shouldDraw = neighbor == null || !cell.IsLinkedTo(neighbor);
                    if (!shouldDraw)
                        continue;

                    // If it's an internal edge, only draw it once (stable dedupe)
                    if (neighbor != null && neighbor.Id < cell.Id)
                        continue;

                    int v1Idx = GetEdgeStartVertex(dir);
                    int v2Idx = (v1Idx + 1) % 6;

                    Vector2 p1 = center + vertexOffsets[v1Idx];
                    Vector2 p2 = center + vertexOffsets[v2Idx];

                    segments.Add(new WallSegment(p1, p2));
                }
            }

            return segments;
        }

        public override IEnumerable<FloorPolygon> GetFloorPolygons()
        {
            var polygons = new List<FloorPolygon>();

            foreach (var cell in allCells.Cast<HexCell>())
            {
                Vector2 center = GetHexCenter(cell);

                Vector3[] vertices = new Vector3[6];
                for (int i = 0; i < 6; i++)
                {
                    vertices[i] = new Vector3(
                        center.x + vertexOffsets[i].x,
                        0,
                        center.y + vertexOffsets[i].y
                    );
                }

                polygons.Add(new FloorPolygon(cell.Id, vertices));
            }

            return polygons;
        }

        public override IEnumerable<WallQuad> GetWallQuads(float wallHeight)
        {
            var quads = new List<WallQuad>();

            foreach (var cell in allCells.Cast<HexCell>())
            {
                Vector2 center = GetHexCenter(cell);

                for (int dir = 0; dir < 6; dir++)
                {
                    var neighbor = cell.GetNeighbor(dir);

                    bool shouldDraw = neighbor == null || !cell.IsLinkedTo(neighbor);
                    if (!shouldDraw)
                        continue;

                    if (neighbor != null && neighbor.Id < cell.Id)
                        continue;

                    int v1Idx = GetEdgeStartVertex(dir);
                    int v2Idx = (v1Idx + 1) % 6;

                    Vector2 p1_2d = center + vertexOffsets[v1Idx];
                    Vector2 p2_2d = center + vertexOffsets[v2Idx];

                    Vector3 p1 = new Vector3(p1_2d.x, 0, p1_2d.y);
                    Vector3 p2 = new Vector3(p2_2d.x, 0, p2_2d.y);

                    quads.Add(new WallQuad(
                        p1,
                        p2,
                        p2 + Vector3.up * wallHeight,
                        p1 + Vector3.up * wallHeight
                    ));
                }
            }

            return quads;
        }

        #endregion

        #region Private Methods - Setup

        private void ComputeVertexOffsets()
        {
            vertexOffsets = new Vector2[6];

            // Pointy-top: first vertex at top (90°), going clockwise
            float[] angles = { 90f, 30f, -30f, -90f, -150f, 150f };

            for (int i = 0; i < 6; i++)
            {
                float rad = angles[i] * Mathf.Deg2Rad;
                vertexOffsets[i] = new Vector2(
                    Mathf.Cos(rad) * cellSize,
                    Mathf.Sin(rad) * cellSize
                );
            }
        }

        private void CreateCells()
        {
            int id = 0;
            for (int row = 0; row < height; row++)
            {
                for (int col = 0; col < width; col++)
                {
                    // Convert offset to axial coordinates
                    // Using "odd-r" offset: odd rows shifted right
                    int q = col - (row / 2);
                    int r = row;

                    var cell = new HexCell(id++, q, r);
                    grid[(q, r)] = cell;
                    AddCell(cell);
                }
            }
        }

        private void ConfigureNeighbors()
        {
            foreach (var cell in allCells.Cast<HexCell>())
            {
                foreach (var direction in DirectionHelper.GetAllHexDirections())
                {
                    var (dq, dr) = DirectionHelper.GetOffset(direction);
                    int nq = cell.Q + dq;
                    int nr = cell.R + dr;

                    var neighbor = GetCellAt(nq, nr);
                    if (neighbor == null)
                        continue;

                    int dirInt = (int)direction;
                    int oppositeInt = (int)DirectionHelper.GetOpposite(direction);

                    cell.SetNeighbor(dirInt, neighbor);
                    neighbor.SetNeighbor(oppositeInt, cell);
                }
            }

            // Debug: detect any remaining one-way neighbor refs
            int totalDirected = 0;
            int oneWay = 0;

            foreach (var cell in allCells.Cast<HexCell>())
            {
                foreach (var direction in DirectionHelper.GetAllHexDirections())
                {
                    int dirInt = (int)direction;
                    var neighbor = cell.GetNeighbor(dirInt);
                    if (neighbor == null) continue;

                    totalDirected++;
                    int oppositeInt = (int)DirectionHelper.GetOpposite(direction);
                    if (neighbor.GetNeighbor(oppositeInt) != cell)
                        oneWay++;
                }
            }

            Debug.Log($"[HexTopology] Total directed neighbor refs: {totalDirected}, one-way refs: {oneWay}");
        }

        #endregion

        #region Private Methods - Geometry Helpers

        /// <summary>
        /// Gets the center position of a hex cell in world coordinates.
        /// </summary>
        private Vector2 GetHexCenter(HexCell cell)
        {
            // For pointy-top hexagons:
            // Horizontal spacing = sqrt(3) * size
            // Vertical spacing = 1.5 * size
            // Odd rows offset by sqrt(3)/2 * size

            float sqrt3 = Mathf.Sqrt(3f);
            float horizSpacing = sqrt3 * cellSize;
            float vertSpacing = 1.5f * cellSize;

            // Convert axial back to offset for positioning
            int row = cell.R;
            int col = cell.Q + (row / 2);

            float x = col * horizSpacing;
            if (row % 2 == 1)
            {
                x += horizSpacing * 0.5f; // Odd rows offset right
            }
            float y = row * vertSpacing;

            return new Vector2(x, y);
        }

        /// <summary>
        /// Gets the starting vertex index for an edge in the given direction.
        /// </summary>
        private int GetEdgeStartVertex(int direction)
        {
            // Direction-to-edge mapping.
            //
            // Vertex order (see header):
            // 0: down, 1: down-right, 2: up-right, 3: up, 4: up-left, 5: down-left
            //
            // HexDirection order (DirectionHelper axial offsets):
            // 0 North (up), 1 NorthEast (up-right), 2 SouthEast (down-right),
            // 3 South (down), 4 SouthWest (down-left), 5 NorthWest (up-left)
            //
            // We draw the wall segment for direction d on the edge between
            // vertex vStart[d] and vStart[d]+1 (wrapping around at 6):
            // - North     (0): v3->v4
            // - NorthEast (1): v2->v3
            // - SouthEast (2): v1->v2
            // - South     (3): v0->v1
            // - SouthWest (4): v5->v0
            // - NorthWest (5): v4->v5

            int[] mapping = { 3, 2, 1, 0, 5, 4 };
            return mapping[direction];
        }

        #endregion
    }
}