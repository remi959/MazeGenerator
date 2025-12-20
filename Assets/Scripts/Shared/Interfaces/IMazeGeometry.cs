using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts.Shared.Interfaces
{
    /// <summary>
    /// Geometry information provided by topologies for rendering.
    /// This makes visualizers completely topology-agnostic!
    /// 
    /// Instead of visualizers knowing about squares, hexes, triangles,
    /// the topology provides generic geometry that any visualizer can render.
    /// </summary>
    public interface IMazeGeometry
    {
        /// <summary>
        /// Bounds of the entire maze.
        /// Used for centering and scaling.
        /// </summary>
        Bounds GetBounds();

        /// <summary>
        /// All wall segments in the maze.
        /// Each segment is a line from start to end point.
        /// Used by Vector and Texture visualizers.
        /// </summary>
        IEnumerable<WallSegment> GetWallSegments();

        /// <summary>
        /// All floor polygons in the maze.
        /// Each polygon is defined by its vertices.
        /// Used by Isometric and 3D visualizers.
        /// </summary>
        IEnumerable<FloorPolygon> GetFloorPolygons();

        /// <summary>
        /// All wall quads in 3D space.
        /// Each quad has 4 vertices defining a wall face.
        /// Used by Isometric and 3D visualizers.
        /// </summary>
        IEnumerable<WallQuad> GetWallQuads(float wallHeight);
    }

    /// <summary>
    /// A line segment representing a wall.
    /// Used for 2D rendering (Vector, Texture).
    /// </summary>
    public struct WallSegment
    {
        public Vector2 Start;
        public Vector2 End;

        public WallSegment(Vector2 start, Vector2 end)
        {
            Start = start;
            End = end;
        }

        public WallSegment(float x1, float y1, float x2, float y2)
        {
            Start = new Vector2(x1, y1);
            End = new Vector2(x2, y2);
        }
    }

    /// <summary>
    /// A polygon representing a floor cell.
    /// Can have any number of vertices (3 for triangles, 4 for squares, 6 for hexes).
    /// </summary>
    public struct FloorPolygon
    {
        public Vector3[] Vertices;
        
        /// <summary>
        /// The cell ID this polygon belongs to (for highlighting during generation).
        /// </summary>
        public int CellId;

        public FloorPolygon(params Vector3[] vertices)
        {
            Vertices = vertices;
            CellId = -1;
        }
        
        public FloorPolygon(int cellId, params Vector3[] vertices)
        {
            Vertices = vertices;
            CellId = cellId;
        }

        public int VertexCount => Vertices?.Length ?? 0;
    }

    /// <summary>
    /// A quad (4-sided polygon) representing a wall face.
    /// Vertices should be in order: bottom-left, bottom-right, top-right, top-left.
    /// </summary>
    public struct WallQuad
    {
        public Vector3 BottomLeft;
        public Vector3 BottomRight;
        public Vector3 TopRight;
        public Vector3 TopLeft;

        public WallQuad(Vector3 bl, Vector3 br, Vector3 tr, Vector3 tl)
        {
            BottomLeft = bl;
            BottomRight = br;
            TopRight = tr;
            TopLeft = tl;
        }

        /// <summary>
        /// Center point of the quad (for sorting/positioning).
        /// </summary>
        public Vector3 Center => (BottomLeft + BottomRight + TopRight + TopLeft) / 4f;

        /// <summary>
        /// Depth key for sorting (back-to-front rendering).
        /// </summary>
        public float DepthKey => -(Center.z + Center.x) - Center.y * 0.1f;
    }
}