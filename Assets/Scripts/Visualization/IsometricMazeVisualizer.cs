using System.Collections.Generic;
using Assets.Scripts.Shared.Interfaces;
using UnityEngine;

namespace Assets.Scripts.Visualization
{
    /// <summary>
    /// Renders mazes in isometric (2.5D) view.
    /// Shape-agnostic: consumes IMazeGeometry floor polygons + wall quads.
    /// </summary>
    public class IsometricMazeVisualizer : MonoBehaviour, IMazeVisualizer
    {
        private const float COS_30 = 0.8660254f;
        private const float SIN_30 = 0.5f;
        
        /// <summary>
        /// Threshold ratio for determining wall color based on edge direction.
        /// If one axis is this much larger than the other, use the dominant axis color.
        /// </summary>
        private const float WALL_DIRECTION_THRESHOLD = 1.2f;

        #region Serialized Fields

        [Header("Isometric Settings")]
        [Tooltip("Pixels per topology unit")]
        [SerializeField] private float cellSize = 32f;

        [Tooltip("Wall height in pixels")]
        [SerializeField] private float wallHeight = 24f;

        [Tooltip("Overall scale multiplier")]
        [SerializeField] private float scale = 1f;

        [Header("Colors")]
        [Tooltip("Color for X-aligned walls (shaded)")]
        [SerializeField] private Color leftColor = new(0.7f, 0.7f, 0.7f);

        [Tooltip("Color for Z-aligned walls (more shaded)")]
        [SerializeField] private Color rightColor = new(0.5f, 0.5f, 0.5f);

        [Tooltip("Color for floor tiles")]
        [SerializeField] private Color floorColor = new(0.3f, 0.3f, 0.3f);

        [Tooltip("Outline color for definition")]
        [SerializeField] private Color outlineColor = new(0.1f, 0.1f, 0.1f);

        [Header("Rendering")]
        [Tooltip("Draw outlines around wall faces for definition")]
        [SerializeField] private bool drawOutlines = true;

        [Tooltip("Line width for outlines")]
        [SerializeField] private int outlineWidth = 1;

        [Tooltip("Extra padding around maze in pixels")]
        [SerializeField] private int padding = 100;

        #endregion

        #region Private Fields

        private Texture2D texture;
        private Color32[] pixels;
        private readonly List<IsoShape> shapes = new List<IsoShape>();
        private IMazeTopology currentTopology;

        private static readonly System.Comparison<IsoShape> ShapeSort = CompareShapes;
        private float[] intersectionBuffer;

        #endregion

        #region Properties

        public Texture2D Texture => texture;
        public IMazeTopology CurrentTopology => currentTopology;

        #endregion

        #region IMazeVisualizer

        public bool SupportsTopology(IMazeTopology topology) => topology != null;

        public void Visualize(IMazeTopology topology)
        {
            if (topology == null) return;

            Clear();
            currentTopology = topology;

            BuildFromGeometry(topology);
            RenderToTexture();
        }

        public void Clear()
        {
            if (texture != null)
            {
                Destroy(texture);
                texture = null;
            }

            shapes.Clear();
            currentTopology = null;
        }

        #endregion

        #region Geometry Build

        private void BuildFromGeometry(IMazeTopology topology)
        {
            shapes.Clear();

            Bounds bounds = topology.GetBounds();
            float pixelsPerUnit = Mathf.Max(0.0001f, cellSize);

            Vector3 originUnits = new Vector3(bounds.min.x, 0f, bounds.min.z);

            // Floors (polygons, any vertex count)
            foreach (var poly in topology.GetFloorPolygons())
            {
                if (poly.Vertices == null || poly.Vertices.Length < 3) continue;

                Vector2[] screen = new Vector2[poly.Vertices.Length];
                Vector3 centerUnits = Vector3.zero;

                for (int i = 0; i < poly.Vertices.Length; i++)
                {
                    Vector3 u = poly.Vertices[i];
                    centerUnits += u;

                    Vector3 px = UnitsToPixels(u, originUnits, pixelsPerUnit);
                    screen[i] = WorldToIso(px);
                }

                centerUnits /= poly.Vertices.Length;

                shapes.Add(new IsoShape
                {
                    vertices = screen,
                    color = floorColor,
                    drawOutline = false,
                    sortWorldUnits = centerUnits,
                    isFloor = true
                });
            }

            // Walls (quads)
            float wallHeightUnits = wallHeight / pixelsPerUnit; // convert pixels→units, then we convert back to pixels in projection
            foreach (var quad in topology.GetWallQuads(wallHeightUnits))
            {
                Vector3 u0 = quad.BottomLeft;
                Vector3 u1 = quad.BottomRight;
                Vector3 u2 = quad.TopRight;
                Vector3 u3 = quad.TopLeft;

                Vector2[] screen = new Vector2[4];
                screen[0] = WorldToIso(UnitsToPixels(u0, originUnits, pixelsPerUnit));
                screen[1] = WorldToIso(UnitsToPixels(u1, originUnits, pixelsPerUnit));
                screen[2] = WorldToIso(UnitsToPixels(u2, originUnits, pixelsPerUnit));
                screen[3] = WorldToIso(UnitsToPixels(u3, originUnits, pixelsPerUnit));

                Vector3 centerUnits = (u0 + u1 + u2 + u3) / 4f;
                Color wallColor = GetWallColorFromEdge(u0, u1);

                shapes.Add(new IsoShape
                {
                    vertices = screen,
                    color = wallColor,
                    drawOutline = drawOutlines,
                    sortWorldUnits = centerUnits,
                    isFloor = false
                });
            }
        }

        private Vector3 UnitsToPixels(Vector3 units, Vector3 originUnits, float pixelsPerUnit)
        {
            // Shift to positive space using bounds-min and scale to pixels.
            return new Vector3(
                (units.x - originUnits.x) * pixelsPerUnit,
                units.y * pixelsPerUnit,
                (units.z - originUnits.z) * pixelsPerUnit
            );
        }

        private Color GetWallColorFromEdge(Vector3 bottomLeftUnits, Vector3 bottomRightUnits)
        {
            Vector3 d = bottomRightUnits - bottomLeftUnits;
            float ax = Mathf.Abs(d.x);
            float az = Mathf.Abs(d.z);

            // Matches your previous rectangular mapping:
            // - X-aligned edges => leftColor
            // - Z-aligned edges => rightColor
            if (ax > az * WALL_DIRECTION_THRESHOLD) return leftColor;
            if (az > ax * WALL_DIRECTION_THRESHOLD) return rightColor;

            return Color.Lerp(leftColor, rightColor, 0.5f);
        }

        #endregion

        #region Isometric Projection

        private Vector2 WorldToIso(Vector3 worldPosPixels)
        {
            float isoX = (worldPosPixels.x - worldPosPixels.z) * COS_30;
            float isoY = worldPosPixels.y - (worldPosPixels.x + worldPosPixels.z) * SIN_30;

            return new Vector2(isoX, isoY) * scale;
        }

        #endregion

        #region Rendering

        private void RenderToTexture()
        {
            // Sort back-to-front
            shapes.Sort(ShapeSort);

            // Compute screen bounds
            Vector2 min = Vector2.one * float.MaxValue;
            Vector2 max = Vector2.one * float.MinValue;

            foreach (var shape in shapes)
            {
                foreach (var v in shape.vertices)
                {
                    min = Vector2.Min(min, v);
                    max = Vector2.Max(max, v);
                }
            }

            if (shapes.Count == 0)
            {
                // Minimal texture fallback
                texture = new Texture2D(64, 64);
                texture.filterMode = FilterMode.Point;
                texture.wrapMode = TextureWrapMode.Clamp;

                pixels = new Color32[64 * 64];
                var clear = (Color32)Color.clear;
                for (int i = 0; i < pixels.Length; i++) pixels[i] = clear;

                texture.SetPixels32(pixels);
                texture.Apply();
                return;
            }

            int width = Mathf.Max(1, (int)(max.x - min.x) + padding * 2);
            int height = Mathf.Max(1, (int)(max.y - min.y) + padding * 2);

            Vector2 offset = -min + Vector2.one * padding;

            texture = new Texture2D(width, height);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;

            pixels = new Color32[width * height];
            var clear32 = (Color32)Color.clear;
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = clear32;

            foreach (var shape in shapes)
                DrawShape(shape, offset);

            texture.SetPixels32(pixels);
            texture.Apply();

            Debug.Log($"[IsometricMazeVisualizer] Generated {width}x{height} texture with {shapes.Count} shapes");
        }

        private void DrawShape(IsoShape shape, Vector2 offset)
        {
            FillPolygon(shape.vertices, offset, (Color32)shape.color);

            if (shape.drawOutline)
            {
                var outline32 = (Color32)outlineColor;
                for (int i = 0; i < shape.vertices.Length; i++)
                {
                    int next = (i + 1) % shape.vertices.Length;
                    DrawLine(shape.vertices[i] + offset, shape.vertices[next] + offset, outline32, outlineWidth);
                }
            }
        }

        #endregion

        #region Drawing Primitives

        private void FillPolygon(Vector2[] vertices, Vector2 offset, Color32 color)
        {
            if (vertices.Length < 3) return;

            if (texture == null || pixels == null) return;

            int texWidth = texture.width;
            int texHeight = texture.height;

            // Ensure intersection buffer is large enough (max intersections per scanline <= vertex count)
            if (intersectionBuffer == null || intersectionBuffer.Length < vertices.Length)
                intersectionBuffer = new float[vertices.Length];

            float minY = float.MaxValue;
            float maxY = float.MinValue;

            for (int i = 0; i < vertices.Length; i++)
            {
                float y = vertices[i].y + offset.y;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }

            int yStart = Mathf.Clamp(Mathf.FloorToInt(minY), 0, texHeight - 1);
            int yEnd = Mathf.Clamp(Mathf.CeilToInt(maxY), 0, texHeight - 1);

            for (int y = yStart; y <= yEnd; y++)
            {
                int intersectionsCount = 0;
                float scanY = y + 0.5f; // sample mid-pixel to reduce edge ambiguity

                for (int i = 0; i < vertices.Length; i++)
                {
                    int next = (i + 1) % vertices.Length;
                    Vector2 v1 = vertices[i] + offset;
                    Vector2 v2 = vertices[next] + offset;

                    // Standard scanline intersection test
                    if ((v1.y <= scanY && v2.y > scanY) || (v2.y <= scanY && v1.y > scanY))
                    {
                        float t = (scanY - v1.y) / (v2.y - v1.y);
                        intersectionBuffer[intersectionsCount++] = v1.x + t * (v2.x - v1.x);
                    }
                }

                if (intersectionsCount < 2) continue;

                // Insertion sort (intersection counts are tiny: triangles/quads/hexes)
                for (int i = 1; i < intersectionsCount; i++)
                {
                    float key = intersectionBuffer[i];
                    int j = i - 1;
                    while (j >= 0 && intersectionBuffer[j] > key)
                    {
                        intersectionBuffer[j + 1] = intersectionBuffer[j];
                        j--;
                    }
                    intersectionBuffer[j + 1] = key;
                }

                int rowStart = y * texWidth;

                for (int i = 0; i < intersectionsCount - 1; i += 2)
                {
                    int x0 = Mathf.Clamp(Mathf.CeilToInt(intersectionBuffer[i]), 0, texWidth - 1);
                    int x1 = Mathf.Clamp(Mathf.FloorToInt(intersectionBuffer[i + 1]), 0, texWidth - 1);
                    if (x1 < x0) continue;

                    int idx = rowStart + x0;
                    int end = rowStart + x1;
                    while (idx <= end)
                    {
                        pixels[idx] = color;
                        idx++;
                    }
                }
            }
        }

        private void DrawLine(Vector2 start, Vector2 end, Color32 color, int thickness = 1)
        {
            int x0 = (int)start.x;
            int y0 = (int)start.y;
            int x1 = (int)end.x;
            int y1 = (int)end.y;

            int dx = Mathf.Abs(x1 - x0);
            int dy = Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;

            int halfThick = thickness / 2;

            while (true)
            {
                for (int tx = -halfThick; tx <= halfThick; tx++)
                {
                    for (int ty = -halfThick; ty <= halfThick; ty++)
                        SetPixel(x0 + tx, y0 + ty, color);
                }

                if (x0 == x1 && y0 == y1) break;

                int e2 = 2 * err;
                if (e2 > -dy) { err -= dy; x0 += sx; }
                if (e2 < dx) { err += dx; y0 += sy; }
            }
        }

        private void SetPixel(int x, int y, Color32 color)
        {
            if (texture == null || pixels == null) return;

            if (x >= 0 && x < texture.width && y >= 0 && y < texture.height)
            {
                int index = y * texture.width + x;
                if (index >= 0 && index < pixels.Length)
                    pixels[index] = color;
            }
        }

        #endregion

        private static int CompareShapes(IsoShape a, IsoShape b)
        {
            float depthA = a.sortWorldUnits.x + a.sortWorldUnits.z;
            float depthB = b.sortWorldUnits.x + b.sortWorldUnits.z;
            int depthCompare = depthA.CompareTo(depthB);

            if (depthCompare != 0) return depthCompare;

            int heightCompare = a.sortWorldUnits.y.CompareTo(b.sortWorldUnits.y);
            if (heightCompare != 0) return heightCompare;

            return a.isFloor.CompareTo(b.isFloor);
        }

        #region Helper Structs

        private struct IsoShape
        {
            public Vector2[] vertices;
            public Color color;
            public bool drawOutline;
            public Vector3 sortWorldUnits;
            public bool isFloor;
        }

        #endregion

        private void OnDestroy() => Clear();
    }
}