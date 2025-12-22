using System.Collections.Generic;
using Assets.Scripts.Shared.Enums;
using Assets.Scripts.Shared.Helpers;
using Assets.Scripts.Shared.Interfaces;
using UnityEngine;
using UnityEngine.UIElements;

namespace Assets.Scripts.Visualization
{
    /// <summary>
    /// Vector-based maze visualizer.
    /// Topology-agnostic: consumes IMazeGeometry wall segments.
    /// Supports cell highlighting for step-by-step generation visualization.
    /// 
    /// COLOR MODES:
    /// The visualizer supports multiple color modes for cell highlighting during generation:
    /// - Solid: Single color with fading trail (default green)
    /// - Rainbow: Full spectrum cycling based on visit order
    /// - Heat: Blue (cold/old) to red (hot/new) gradient
    /// - Ocean: Deep blue to seafoam green gradient
    /// - Neon: Purple to magenta gradient
    /// - Grayscale: Dark to light gray gradient
    /// 
    /// Each mode uses the trail system where recent cells are tracked and colored
    /// based on their position in the visit history.
    /// </summary>
    public class VectorMazeVisualizer : MonoBehaviour, IMazeVisualizer
    {
        #region Serialized Fields

        [Header("Colors")]
        [SerializeField] private Color wallColor = Color.black;
        [SerializeField] private Color pathColor = Color.white;

        [Header("Highlight Colors")]
        [SerializeField] private Color highlightColor = Colors.VectorHighlight;
        [SerializeField] private Color trailColor = Colors.VectorTrail;

        [Header("Size Settings")]
        [Tooltip("Pixels per topology unit")]
        [SerializeField] private float cellSize = 20f;

        [Header("Wall Settings")]
        [SerializeField] private float wallThickness = 2f;
        [SerializeField] private LineCap lineCap = LineCap.Round;
        [SerializeField] private LineJoin lineJoin = LineJoin.Round;

        [Header("Highlight Settings")]
        [Tooltip("Number of recent cells to show in the trail")]
        [SerializeField] private int trailLength = 20;

        #endregion

        #region Private Fields

        private IMazeTopology currentTopology;
        private readonly List<WallSegment> wallSegments = new();
        private readonly List<CellPolygon> cellPolygons = new();
        private readonly Dictionary<int, float> cellHighlights = new();
        private readonly Queue<int> recentCells = new();
        private Vector2 mazeSize;
        private float scale;
        private float offsetX;
        private float offsetY;

        private HighlightColorMode colorMode = HighlightColorMode.Solid;

        #endregion

        #region Properties

        public IMazeTopology CurrentTopology => currentTopology;
        public IReadOnlyList<WallSegment> WallSegments => wallSegments;
        public IReadOnlyList<CellPolygon> CellPolygons => cellPolygons;
        public IReadOnlyDictionary<int, float> CellHighlights => cellHighlights;
        public Vector2 MazeSize => mazeSize;

        public Color WallColor => wallColor;
        public Color PathColor => pathColor;
        public Color HighlightColor => highlightColor;
        public Color TrailColor => trailColor;

        public HighlightColorMode ColorMode
        {
            get => colorMode;
            set => colorMode = value;
        }

        public float WallThickness => wallThickness;
        public LineCap LineCapStyle => lineCap;
        public LineJoin LineJoinStyle => lineJoin;

        #endregion

        #region IMazeVisualizer

        public bool SupportsTopology(IMazeTopology topology) => topology != null;

        public void Visualize(IMazeTopology topology)
        {
            if (topology == null) return;

            currentTopology = topology;
            wallSegments.Clear();
            cellPolygons.Clear();

            Bounds bounds = topology.GetBounds();

            scale = Mathf.Max(0.0001f, cellSize);

            float padding = Mathf.Max(wallThickness, scale);
            offsetX = -bounds.min.x * scale + padding;
            offsetY = -bounds.min.z * scale + padding;

            float width = Mathf.Max(0f, bounds.size.x) * scale + padding * 2f;
            float height = Mathf.Max(0f, bounds.size.z) * scale + padding * 2f;
            mazeSize = new Vector2(width, height);

            // Build floor polygons for highlighting
            foreach (var poly in topology.GetFloorPolygons())
            {
                if (poly.Vertices == null || poly.Vertices.Length < 3) continue;

                Vector2[] screenVerts = new Vector2[poly.Vertices.Length];
                for (int i = 0; i < poly.Vertices.Length; i++)
                {
                    screenVerts[i] = new Vector2(
                        poly.Vertices[i].x * scale + offsetX,
                        poly.Vertices[i].z * scale + offsetY
                    );
                }
                cellPolygons.Add(new CellPolygon(poly.CellId, screenVerts));
            }

            // Build wall segments
            foreach (var segment in topology.GetWallSegments())
            {
                AddWall(
                    segment.Start.x * scale + offsetX,
                    segment.Start.y * scale + offsetY,
                    segment.End.x * scale + offsetX,
                    segment.End.y * scale + offsetY
                );
            }
        }

        public void Clear()
        {
            currentTopology = null;
            wallSegments.Clear();
            cellPolygons.Clear();
            ClearHighlights();
            mazeSize = Vector2.zero;
        }

        #endregion

        #region Highlight Methods

        /// <summary>
        /// Highlights a cell as the current active cell, with trail effect for recent cells.
        /// </summary>
        public void HighlightCell(int cellId)
        {
            // Add to recent cells queue
            recentCells.Enqueue(cellId);

            // Remove old cells from queue
            while (recentCells.Count > trailLength) recentCells.Dequeue();

            // Rebuild highlight intensities
            cellHighlights.Clear();

            int index = 0;
            int count = recentCells.Count;
            foreach (int id in recentCells)
            {
                // Newer cells have higher intensity (closer to 1.0)
                float intensity = (float)(index + 1) / count;
                cellHighlights[id] = intensity;
                index++;
            }
        }

        /// <summary>
        /// Clears all cell highlights.
        /// </summary>
        public void ClearHighlights()
        {
            cellHighlights.Clear();
            recentCells.Clear();
        }

        /// <summary>
        /// Gets the color for a cell based on its intensity and the current color mode.
        /// Intensity ranges from 0 (oldest in trail) to 1 (newest/current cell).
        /// </summary>
        /// <param name="intensity">Value from 0 to 1 indicating cell age in trail.</param>
        /// <returns>The computed color for this cell.</returns>
        public Color GetColorForIntensity(float intensity)
        {
            return HighlightColorCalculator.GetColor(colorMode, intensity, trailColor, highlightColor);
        }

        #endregion

        #region Helpers

        private void AddWall(float x1, float y1, float x2, float y2)
        {
            wallSegments.Add(new WallSegment(x1, y1, x2, y2));
        }

        #endregion
    }

    /// <summary>
    /// A cell polygon in screen coordinates for rendering.
    /// </summary>
    public struct CellPolygon
    {
        public int CellId;
        public Vector2[] Vertices;

        public CellPolygon(int cellId, Vector2[] vertices)
        {
            CellId = cellId;
            Vertices = vertices;
        }
    }
}