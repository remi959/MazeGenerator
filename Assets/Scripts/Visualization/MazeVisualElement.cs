using UnityEngine;
using UnityEngine.UIElements;

namespace Assets.Scripts.Visualization
{
    /// <summary>
    /// Custom VisualElement for rendering the vector maze.
    /// </summary>
    [UxmlElement]
    public partial class MazeVisualElement : VisualElement
    {
        #region Constants

        private const int MAX_WALLS_PER_BATCH = 2000;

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

            float width = contentRect.width > 0 ? contentRect.width : 200;
            float height = contentRect.height > 0 ? contentRect.height : 200;

            // Draw placeholder rectangle
            painter.fillColor = new Color(0.2f, 0.2f, 0.2f);
            painter.BeginPath();
            painter.MoveTo(new Vector2(0, 0));
            painter.LineTo(new Vector2(width, 0));
            painter.LineTo(new Vector2(width, height));
            painter.LineTo(new Vector2(0, height));
            painter.ClosePath();
            painter.Fill();

            // Draw "No Maze" cross
            painter.strokeColor = new Color(0.4f, 0.4f, 0.4f);
            painter.lineWidth = 2;
            painter.BeginPath();
            painter.MoveTo(new Vector2(10, 10));
            painter.LineTo(new Vector2(width - 10, height - 10));
            painter.MoveTo(new Vector2(width - 10, 10));
            painter.LineTo(new Vector2(10, height - 10));
            painter.Stroke();
        }

        #endregion
    }
}