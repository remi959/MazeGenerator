using System.Collections.Generic;
using Assets.Scripts.Shared.Interfaces;
using UnityEngine;
using UnityEngine.UIElements;

namespace Assets.Scripts.Visualization
{
    /// <summary>
    /// Vector-based maze visualizer.
    /// Topology-agnostic: consumes IMazeGeometry wall segments.
    /// </summary>
    public class VectorMazeVisualizer : MonoBehaviour, IMazeVisualizer
    {
        #region Serialized Fields

        [Header("Colors")]
        [SerializeField] private Color wallColor = Color.black;
        [SerializeField] private Color pathColor = Color.white;

        [Header("Size Settings")]
        [Tooltip("Pixels per topology unit")]
        [SerializeField] private float cellSize = 20f;

        [Header("Wall Settings")]
        [SerializeField] private float wallThickness = 2f;
        [SerializeField] private LineCap lineCap = LineCap.Round;
        [SerializeField] private LineJoin lineJoin = LineJoin.Round;

        #endregion

        #region Private Fields

        private IMazeTopology currentTopology;
        private readonly List<WallSegment> wallSegments = new List<WallSegment>();
        private Vector2 mazeSize;

        #endregion

        #region Properties

        public IMazeTopology CurrentTopology => currentTopology;
        public IReadOnlyList<WallSegment> WallSegments => wallSegments;
        public Vector2 MazeSize => mazeSize;

        public Color WallColor => wallColor;
        public Color PathColor => pathColor;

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

            Bounds bounds = topology.GetBounds();

            float scale = Mathf.Max(0.0001f, cellSize);

            float padding = Mathf.Max(wallThickness, scale);
            float offsetX = -bounds.min.x * scale + padding;
            float offsetY = -bounds.min.z * scale + padding;

            float width = Mathf.Max(0f, bounds.size.x) * scale + padding * 2f;
            float height = Mathf.Max(0f, bounds.size.z) * scale + padding * 2f;
            mazeSize = new Vector2(width, height);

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
            mazeSize = Vector2.zero;
        }

        #endregion

        #region Helpers

        private void AddWall(float x1, float y1, float x2, float y2)
        {
            wallSegments.Add(new WallSegment(x1, y1, x2, y2));
        }

        #endregion
    }
}