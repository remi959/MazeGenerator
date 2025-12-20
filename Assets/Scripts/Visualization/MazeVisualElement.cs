using UnityEngine;
using UnityEngine.UIElements;

namespace Assets.Scripts.Visualization
{
    /// <summary>
    /// Custom VisualElement for rendering the vector maze.
    /// Supports cell highlighting for step-by-step generation visualization.
    /// </summary>
    [UxmlElement]
    public partial class MazeVisualElement : VisualElement
    {
        #region Constants

        private const int MAX_WALLS_PER_BATCH = 2000;
        private const float DEFAULT_PLACEHOLDER_SIZE = 200f;
        private const float PLACEHOLDER_BACKGROUND_GRAY = 0.2f;
        private const float PLACEHOLDER_CROSS_GRAY = 0.4f;
        private const float PLACEHOLDER_LINE_WIDTH = 2f;
        private const float PLACEHOLDER_CROSS_MARGIN = 10f;

        #endregion

        #region Properties

        public VectorMazeVisualizer Visualizer { get; set; }

        [UxmlAttribute]
        public float Zoom { get; set; } = 1.0f;

        #endregion

        #region Constructor

        public MazeVisualElement()
        {
            generateVisualContent += OnGenerateVisualContent;
        }

        #endregion

        #region Visual Content Generation

        private void OnGenerateVisualContent(MeshGenerationContext context)
        {
            if (Visualizer == null || Visualizer.WallSegments == null || Visualizer.WallSegments.Count == 0)
            {
                DrawPlaceholder(context);
                return;
            }

            var painter = context.painter2D;
            var mazeSize = Visualizer.MazeSize;

            float scaledWidth = mazeSize.x * Zoom;
            float scaledHeight = mazeSize.y * Zoom;

            style.width = scaledWidth;
            style.height = scaledHeight;

            DrawBackground(painter, scaledWidth, scaledHeight);
            DrawCellHighlights(painter);
            DrawWalls(painter);
        }

        private void DrawBackground(Painter2D painter, float width, float height)
        {
            painter.fillColor = Visualizer.PathColor;
            painter.BeginPath();
            painter.MoveTo(new Vector2(0, 0));
            painter.LineTo(new Vector2(width, 0));
            painter.LineTo(new Vector2(width, height));
            painter.LineTo(new Vector2(0, height));
            painter.ClosePath();
            painter.Fill();
        }

        private void DrawCellHighlights(Painter2D painter)
        {
            var cellPolygons = Visualizer.CellPolygons;
            var highlights = Visualizer.CellHighlights;
            
            if (cellPolygons == null || highlights == null || highlights.Count == 0)
                return;

            Color highlightColor = Visualizer.HighlightColor;
            Color trailColor = Visualizer.TrailColor;

            foreach (var poly in cellPolygons)
            {
                if (!highlights.TryGetValue(poly.CellId, out float intensity))
                    continue;

                if (poly.Vertices == null || poly.Vertices.Length < 3)
                    continue;

                // Lerp between trail color (low intensity) and highlight color (high intensity)
                Color cellColor = Color.Lerp(trailColor, highlightColor, intensity);
                painter.fillColor = cellColor;

                painter.BeginPath();
                painter.MoveTo(poly.Vertices[0] * Zoom);
                for (int i = 1; i < poly.Vertices.Length; i++)
                    painter.LineTo(poly.Vertices[i] * Zoom);
                painter.ClosePath();
                painter.Fill();
            }
        }

        private void DrawWalls(Painter2D painter)
        {
            var walls = Visualizer.WallSegments;
            int totalWalls = walls.Count;

            painter.lineWidth = Visualizer.WallThickness * Zoom;
            painter.lineCap = Visualizer.LineCapStyle;
            painter.lineJoin = Visualizer.LineJoinStyle;
            painter.strokeColor = Visualizer.WallColor;

            int batchStart = 0;
            while (batchStart < totalWalls)
            {
                int batchEnd = Mathf.Min(batchStart + MAX_WALLS_PER_BATCH, totalWalls);

                painter.BeginPath();

                for (int i = batchStart; i < batchEnd; i++)
                {
                    var wall = walls[i];
                    Vector2 start = wall.Start * Zoom;
                    Vector2 end = wall.End * Zoom;

                    painter.MoveTo(start);
                    painter.LineTo(end);
                }

                painter.Stroke();
                batchStart = batchEnd;
            }
        }

        private void DrawPlaceholder(MeshGenerationContext context)
        {
            var painter = context.painter2D;

            float width = contentRect.width > 0 ? contentRect.width : DEFAULT_PLACEHOLDER_SIZE;
            float height = contentRect.height > 0 ? contentRect.height : DEFAULT_PLACEHOLDER_SIZE;

            // Draw placeholder rectangle
            painter.fillColor = new Color(PLACEHOLDER_BACKGROUND_GRAY, PLACEHOLDER_BACKGROUND_GRAY, PLACEHOLDER_BACKGROUND_GRAY);
            painter.BeginPath();
            painter.MoveTo(new Vector2(0, 0));
            painter.LineTo(new Vector2(width, 0));
            painter.LineTo(new Vector2(width, height));
            painter.LineTo(new Vector2(0, height));
            painter.ClosePath();
            painter.Fill();

            // Draw "No Maze" cross
            painter.strokeColor = new Color(PLACEHOLDER_CROSS_GRAY, PLACEHOLDER_CROSS_GRAY, PLACEHOLDER_CROSS_GRAY);
            painter.lineWidth = PLACEHOLDER_LINE_WIDTH;
            painter.BeginPath();
            painter.MoveTo(new Vector2(PLACEHOLDER_CROSS_MARGIN, PLACEHOLDER_CROSS_MARGIN));
            painter.LineTo(new Vector2(width - PLACEHOLDER_CROSS_MARGIN, height - PLACEHOLDER_CROSS_MARGIN));
            painter.MoveTo(new Vector2(width - PLACEHOLDER_CROSS_MARGIN, PLACEHOLDER_CROSS_MARGIN));
            painter.LineTo(new Vector2(PLACEHOLDER_CROSS_MARGIN, height - PLACEHOLDER_CROSS_MARGIN));
            painter.Stroke();
        }

        #endregion
    }
}