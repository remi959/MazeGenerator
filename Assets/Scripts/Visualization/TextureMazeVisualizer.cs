using Assets.Scripts.Shared.Interfaces;
using UnityEngine;

namespace Assets.Scripts.Visualization
{
    /// <summary>
    /// Texture-based maze visualizer.
    /// Topology-agnostic: consumes IMazeGeometry wall segments.
    /// </summary>
    public class TextureMazeVisualizer : MonoBehaviour, IMazeVisualizer
    {
        #region Serialized Fields

        [Header("Colors")]
        [SerializeField] private Color wallColor = Color.black;
        [SerializeField] private Color pathColor = Color.white;

        [Header("Size Settings")]
        [SerializeField] private int cellSize = 20;
        [SerializeField] private int targetTextureSize = 800;
        [SerializeField] private bool autoScale = true;

        [Header("Wall Settings")]
        [Range(0.05f, 0.3f)]
        [SerializeField] private float wallThicknessRatio = 0.15f;
        [SerializeField] private int minWallThickness = 1;

        #endregion

        #region Private Fields

        private Texture2D mazeTexture;
        private Color[] pixels;
        private int texWidth;
        private int texHeight;
        private int currentWallThickness;

        #endregion

        #region Properties

        public Texture2D MazeTexture => mazeTexture;
        public int TextureWidth => texWidth;
        public int TextureHeight => texHeight;

        #endregion

        #region IMazeVisualizer

        public bool SupportsTopology(IMazeTopology topology) => topology != null;

        public void Visualize(IMazeTopology topology)
        {
            if (topology == null) return;
            Clear();

            RenderFromGeometry(topology);
        }

        public void Clear()
        {
            Destroy(mazeTexture);
            mazeTexture = null;
        }

        #endregion

        #region Generic Rendering

        private void RenderFromGeometry(IMazeTopology topology)
        {
            Bounds bounds = topology.GetBounds();

            float maxDimUnits = Mathf.Max(0.0001f, Mathf.Max(bounds.size.x, bounds.size.z));
            int pixelsPerUnit = GetPixelsPerUnit(maxDimUnits);
            currentWallThickness = CalculateWallThickness(pixelsPerUnit);

            int padding = Mathf.Max(2, currentWallThickness + 1);
            texWidth = Mathf.CeilToInt(bounds.size.x * pixelsPerUnit) + padding * 2 + 1;
            texHeight = Mathf.CeilToInt(bounds.size.z * pixelsPerUnit) + padding * 2 + 1;

            CreateTexture();
            Fill(pathColor);

            foreach (var segment in topology.GetWallSegments())
            {
                int x1 = Mathf.RoundToInt((segment.Start.x - bounds.min.x) * pixelsPerUnit) + padding;
                int y1 = Mathf.RoundToInt((segment.Start.y - bounds.min.z) * pixelsPerUnit) + padding;
                int x2 = Mathf.RoundToInt((segment.End.x - bounds.min.x) * pixelsPerUnit) + padding;
                int y2 = Mathf.RoundToInt((segment.End.y - bounds.min.z) * pixelsPerUnit) + padding;

                DrawThickLine(x1, y1, x2, y2, currentWallThickness, wallColor);
            }

            Apply();
        }

        private int GetPixelsPerUnit(float maxDimUnits)
        {
            if (!autoScale) return Mathf.Max(1, cellSize);
            return Mathf.Clamp(Mathf.RoundToInt(targetTextureSize / maxDimUnits), 4, 100);
        }

        #endregion

        #region Drawing Helpers

        private void CreateTexture()
        {
            mazeTexture = new Texture2D(texWidth, texHeight);
            mazeTexture.filterMode = FilterMode.Point;
            mazeTexture.wrapMode = TextureWrapMode.Clamp;
            pixels = new Color[texWidth * texHeight];
        }

        private void Fill(Color color)
        {
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = color;
        }

        private void Apply()
        {
            if (mazeTexture != null && pixels != null)
            {
                mazeTexture.SetPixels(pixels);
                mazeTexture.Apply();
                Debug.Log($"[TextureMazeVisualizer] Generated {texWidth}x{texHeight} texture");
            }
        }

        private void SetPixel(int x, int y, Color color)
        {
            if (x >= 0 && x < texWidth && y >= 0 && y < texHeight)
                pixels[y * texWidth + x] = color;
        }

        private void DrawThickLine(int x0, int y0, int x1, int y1, int thickness, Color color)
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
                        SetPixel(x0 + tx, y0 + ty, color);
                    }
                }

                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 > -dy) { err -= dy; x0 += sx; }
                if (e2 < dx) { err += dx; y0 += sy; }
            }
        }

        private int CalculateWallThickness(int cellSize)
        {
            int calculated = Mathf.RoundToInt(cellSize * wallThicknessRatio);
            return Mathf.Max(minWallThickness, calculated);
        }

        #endregion

        private void OnDestroy() => Clear();
    }
}