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
    /// Rectangular topology with topology-agnostic geometry.
    /// Provides rendering instructions that ANY visualizer can use!
    /// </summary>
    public class RectangularTopology : TopologyBase
    {
        #region Fields

        private SquareCell[,] grid;
        private int width;
        private int height;
        private float cellSize = 1f;

        #endregion

        #region Properties

        public override TopologyType Type => TopologyType.Rectangular;
        public int Width => width;
        public int Height => height;

        #endregion

        #region IMazeTopology Implementation

        public override void Initialize(MazeSettings settings)
        {
            width = settings.Width;
            height = settings.Height;

            grid = new SquareCell[width, height];
            InitializeCellList(width * height);

            CreateCells();
            ConfigureNeighbors();
        }

        public SquareCell GetCellAt(int x, int y)
        {
            if (!IsInBounds(x, y)) return null;
            return grid[x, y];
        }

        #endregion

        #region IMazeGeometry Implementation

        public override Bounds GetBounds()
        {
            Vector3 center = new Vector3(width * cellSize / 2f, 0, height * cellSize / 2f);
            Vector3 size = new Vector3(width * cellSize, 0, height * cellSize);
            return new Bounds(center, size);
        }

        public override IEnumerable<WallSegment> GetWallSegments()
        {
            var segments = new List<WallSegment>();

            // Outer border
            segments.Add(new WallSegment(0, 0, width * cellSize, 0)); // Bottom
            segments.Add(new WallSegment(0, height * cellSize, width * cellSize, height * cellSize)); // Top
            segments.Add(new WallSegment(0, 0, 0, height * cellSize)); // Left
            segments.Add(new WallSegment(width * cellSize, 0, width * cellSize, height * cellSize)); // Right

            // Internal walls
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    var cell = GetCellAt(x, y);
                    if (cell == null) continue;

                    float px = x * cellSize;
                    float py = y * cellSize;

                    // East wall (only if not at right edge)
                    if (x < width - 1 && cell.HasWall((int)SquareDirection.East))
                    {
                        segments.Add(new WallSegment(
                            px + cellSize, py,
                            px + cellSize, py + cellSize
                        ));
                    }

                    // North wall (only if not at top edge)
                    if (y < height - 1 && cell.HasWall((int)SquareDirection.North))
                    {
                        segments.Add(new WallSegment(
                            px, py + cellSize,
                            px + cellSize, py + cellSize
                        ));
                    }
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
                    
                    float x0 = x * cellSize;
                    float z0 = y * cellSize;
                    float x1 = (x + 1) * cellSize;
                    float z1 = (y + 1) * cellSize;

                    // Square floor polygon (4 vertices)
                    polygons.Add(new FloorPolygon(
                        cell.Id,
                        new Vector3(x0, 0, z0),
                        new Vector3(x1, 0, z0),
                        new Vector3(x1, 0, z1),
                        new Vector3(x0, 0, z1)
                    ));
                }
            }

            return polygons;
        }

        public override IEnumerable<WallQuad> GetWallQuads(float wallHeight)
        {
            var quads = new List<WallQuad>();

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    var cell = GetCellAt(x, y);
                    if (cell == null) continue;

                    float x0 = x * cellSize;
                    float z0 = y * cellSize;
                    float x1 = (x + 1) * cellSize;
                    float z1 = (y + 1) * cellSize;

                    // North wall
                    if (cell.HasWall((int)SquareDirection.North) || y == height - 1)
                    {
                        quads.Add(new WallQuad(
                            new Vector3(x0, 0, z1),
                            new Vector3(x1, 0, z1),
                            new Vector3(x1, wallHeight, z1),
                            new Vector3(x0, wallHeight, z1)
                        ));
                    }

                    // East wall
                    if (cell.HasWall((int)SquareDirection.East) || x == width - 1)
                    {
                        quads.Add(new WallQuad(
                            new Vector3(x1, 0, z0),
                            new Vector3(x1, 0, z1),
                            new Vector3(x1, wallHeight, z1),
                            new Vector3(x1, wallHeight, z0)
                        ));
                    }

                    // West wall (border only)
                    if (x == 0)
                    {
                        quads.Add(new WallQuad(
                            new Vector3(x0, 0, z0),
                            new Vector3(x0, 0, z1),
                            new Vector3(x0, wallHeight, z1),
                            new Vector3(x0, wallHeight, z0)
                        ));
                    }

                    // South wall (border only)
                    if (y == 0)
                    {
                        quads.Add(new WallQuad(
                            new Vector3(x0, 0, z0),
                            new Vector3(x1, 0, z0),
                            new Vector3(x1, wallHeight, z0),
                            new Vector3(x0, wallHeight, z0)
                        ));
                    }
                }
            }

            return quads;
        }

        #endregion

        #region Private Methods

        private void CreateCells()
        {
            int id = 0;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    var cell = new SquareCell(id++, x, y);
                    grid[x, y] = cell;
                    AddCell(cell);
                }
        }

        private void ConfigureNeighbors()
        {
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    ConfigureCellNeighbors(grid[x, y], x, y);
        }

        private void ConfigureCellNeighbors(SquareCell cell, int x, int y)
        {
            foreach (var direction in DirectionHelper.GetAllSquareDirections())
            {
                var (dx, dy) = DirectionHelper.GetOffset(direction);
                int nx = x + dx;
                int ny = y + dy;

                if (IsInBounds(nx, ny))
                    cell.SetNeighbor((int)direction, grid[nx, ny]);
            }
        }

        private bool IsInBounds(int x, int y) => x >= 0 && x < width && y >= 0 && y < height;

        #endregion
    }
}