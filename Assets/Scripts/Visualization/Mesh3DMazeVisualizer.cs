using System.Collections.Generic;
using Assets.Scripts.Shared.Interfaces;
using UnityEngine;

namespace Assets.Scripts.Visualization
{
    /// <summary>
    /// 3D Mesh maze visualizer.
    /// Shape-agnostic: consumes IMazeGeometry floor polygons + wall quads.
    /// </summary>
    public class Mesh3DMazeVisualizer : MonoBehaviour, IMazeVisualizer
    {
        #region Serialized Fields

        [Header("Colors")]
        [SerializeField] private Color wallColor = Color.black;
        [SerializeField] private Color floorColor = Color.white;

        [Header("Dimensions")]
        [Tooltip("World units per topology unit (topologies typically use 1 unit per cell-size)")]
        [SerializeField] private float cellSize = 1f;

        [Tooltip("Wall height in world units")]
        [SerializeField] private float wallHeight = 0.5f;

        [Header("Preview Texture")]
        [SerializeField] private int previewTextureSize = 1024;

        [Header("Preview Rendering")]
        [SerializeField] private int previewWallThickness = 2;
        [SerializeField] private int previewPadding = 8;

        #endregion

        #region Private Fields

        private GameObject mazeRoot;
        private Texture2D previewTexture;

        #endregion

        #region Properties

        public Texture2D Texture => previewTexture;

        #endregion

        #region IMazeVisualizer

        public bool SupportsTopology(IMazeTopology topology) => topology != null;

        public void Visualize(IMazeTopology topology)
        {
            if (topology == null) return;
            Clear();

            Render3DFromGeometry(topology);
            GeneratePreviewTextureFromGeometry(topology);
        }

        public void Clear()
        {
            if (mazeRoot != null)
            {
                Destroy(mazeRoot);
                mazeRoot = null;
            }

            if (previewTexture != null)
            {
                Destroy(previewTexture);
                previewTexture = null;
            }
        }

        #endregion

        #region 3D Rendering (Geometry-driven)

        private void Render3DFromGeometry(IMazeTopology topology)
        {
            mazeRoot = new GameObject("Maze3D");

            Bounds bounds = topology.GetBounds();
            float scale = Mathf.Max(0.0001f, cellSize);

            Vector3 originUnits = new Vector3(bounds.min.x, 0f, bounds.min.z);

            // Floor
            GameObject floorObj = new GameObject("Floor");
            floorObj.transform.SetParent(mazeRoot.transform, false);

            var floorFilter = floorObj.AddComponent<MeshFilter>();
            var floorRenderer = floorObj.AddComponent<MeshRenderer>();
            floorRenderer.material = new Material(Shader.Find("Standard")) { color = floorColor };

            Mesh floorMesh = BuildFloorMesh(topology, originUnits, scale);
            floorFilter.sharedMesh = floorMesh;

            // Walls
            GameObject wallsObj = new GameObject("Walls");
            wallsObj.transform.SetParent(mazeRoot.transform, false);

            var wallFilter = wallsObj.AddComponent<MeshFilter>();
            var wallRenderer = wallsObj.AddComponent<MeshRenderer>();
            wallRenderer.material = new Material(Shader.Find("Standard")) { color = wallColor };

            Mesh wallMesh = BuildWallMesh(topology, originUnits, scale);
            wallFilter.sharedMesh = wallMesh;
        }

        private Mesh BuildFloorMesh(IMazeTopology topology, Vector3 originUnits, float scale)
        {
            var vertices = new List<Vector3>(4096);
            var triangles = new List<int>(8192);

            foreach (var poly in topology.GetFloorPolygons())
            {
                if (poly.Vertices == null || poly.Vertices.Length < 3) continue;

                int baseIndex = vertices.Count;

                for (int i = 0; i < poly.Vertices.Length; i++)
                {
                    Vector3 v = poly.Vertices[i];
                    v = new Vector3(v.x - originUnits.x, v.y, v.z - originUnits.z) * scale;
                    vertices.Add(v);
                }

                // Fan triangulation (assumes convex polygons: triangles, quads, hexes)
                for (int i = 1; i < poly.Vertices.Length - 1; i++)
                {
                    triangles.Add(baseIndex + 0);
                    triangles.Add(baseIndex + i);
                    triangles.Add(baseIndex + i + 1);
                }
            }

            var mesh = new Mesh();
            if (vertices.Count == 0)
            {
                // Fallback: flat quad using bounds size
                mesh.vertices = new[]
                {
                    Vector3.zero,
                    new Vector3(1,0,0),
                    new Vector3(1,0,1),
                    new Vector3(0,0,1)
                };
                mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            }
            else
            {
                mesh.SetVertices(vertices);
                mesh.SetTriangles(triangles, 0);
            }

            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private Mesh BuildWallMesh(IMazeTopology topology, Vector3 originUnits, float scale)
        {
            var vertices = new List<Vector3>(8192);
            var triangles = new List<int>(16384);

            // Convert world wall height to topology-units so scaling produces correct world height.
            float wallHeightUnits = wallHeight / Mathf.Max(0.0001f, scale);

            foreach (var quad in topology.GetWallQuads(wallHeightUnits))
            {
                int baseIndex = vertices.Count;

                Vector3 bl = quad.BottomLeft;
                Vector3 br = quad.BottomRight;
                Vector3 tr = quad.TopRight;
                Vector3 tl = quad.TopLeft;

                bl = new Vector3(bl.x - originUnits.x, bl.y, bl.z - originUnits.z) * scale;
                br = new Vector3(br.x - originUnits.x, br.y, br.z - originUnits.z) * scale;
                tr = new Vector3(tr.x - originUnits.x, tr.y, tr.z - originUnits.z) * scale;
                tl = new Vector3(tl.x - originUnits.x, tl.y, tl.z - originUnits.z) * scale;

                vertices.Add(bl);
                vertices.Add(br);
                vertices.Add(tr);
                vertices.Add(tl);

                // Front face
                triangles.Add(baseIndex + 0);
                triangles.Add(baseIndex + 1);
                triangles.Add(baseIndex + 2);

                triangles.Add(baseIndex + 0);
                triangles.Add(baseIndex + 2);
                triangles.Add(baseIndex + 3);

                // Back face (double-sided so we never lose walls due to winding)
                triangles.Add(baseIndex + 0);
                triangles.Add(baseIndex + 2);
                triangles.Add(baseIndex + 1);

                triangles.Add(baseIndex + 0);
                triangles.Add(baseIndex + 3);
                triangles.Add(baseIndex + 2);
            }

            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        #endregion

        #region Preview Texture (Geometry-driven)

        private void GeneratePreviewTextureFromGeometry(IMazeTopology topology)
        {
            Bounds bounds = topology.GetBounds();
            float maxDimUnits = Mathf.Max(0.0001f, Mathf.Max(bounds.size.x, bounds.size.z));

            int pixelsPerUnit = Mathf.Clamp(
                Mathf.FloorToInt(previewTextureSize / maxDimUnits),
                4,
                256
            );

            int texWidth = Mathf.CeilToInt(bounds.size.x * pixelsPerUnit) + previewPadding * 2 + 1;
            int texHeight = Mathf.CeilToInt(bounds.size.z * pixelsPerUnit) + previewPadding * 2 + 1;

            previewTexture = new Texture2D(texWidth, texHeight);
            previewTexture.filterMode = FilterMode.Point;
            previewTexture.wrapMode = TextureWrapMode.Clamp;

            Color[] pixels = new Color[texWidth * texHeight];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = floorColor;

            foreach (var segment in topology.GetWallSegments())
            {
                int x1 = Mathf.RoundToInt((segment.Start.x - bounds.min.x) * pixelsPerUnit) + previewPadding;
                int y1 = Mathf.RoundToInt((segment.Start.y - bounds.min.z) * pixelsPerUnit) + previewPadding;
                int x2 = Mathf.RoundToInt((segment.End.x - bounds.min.x) * pixelsPerUnit) + previewPadding;
                int y2 = Mathf.RoundToInt((segment.End.y - bounds.min.z) * pixelsPerUnit) + previewPadding;

                DrawThickLine(pixels, texWidth, texHeight, x1, y1, x2, y2, Mathf.Max(1, previewWallThickness), wallColor);
            }

            previewTexture.SetPixels(pixels);
            previewTexture.Apply();
        }

        private void DrawThickLine(Color[] pixels, int width, int height, int x0, int y0, int x1, int y1, int thickness, Color color)
        {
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
                    {
                        int px = x0 + tx;
                        int py = y0 + ty;
                        if (px >= 0 && px < width && py >= 0 && py < height)
                            pixels[py * width + px] = color;
                    }
                }

                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 > -dy) { err -= dy; x0 += sx; }
                if (e2 < dx) { err += dx; y0 += sy; }
            }
        }

        #endregion

        private void OnDestroy() => Clear();
    }
}