using System;
using Assets.Scripts.Shared.Interfaces;
using Assets.Scripts.Visualization;
using UnityEngine;
using UnityEngine.UIElements;

namespace Assets.Scripts.UI
{
    /// <summary>
    /// Manages visualization mode switching and rendering.
    /// </summary>
    public class VisualizationManager
    {
        #region Enums

        /// <summary>
        /// Available visualization modes.
        /// </summary>
        public enum VisualizationMode
        {
            Vector = 0,
            Texture = 1,
            Isometric = 2
        }

        #endregion

        #region Fields

        private readonly VisualizerRegistry registry;
        private readonly VisualElement mazeContainer;
        private readonly MazeVisualElement mazeVisualElement;
        private readonly VisualElement textureElement;

        private VisualizationMode currentMode = VisualizationMode.Vector;

        #endregion

        #region Events

        /// <summary>
        /// Fired when visualization mode changes.
        /// </summary>
        public event Action<VisualizationMode> OnModeChanged;

        /// <summary>
        /// Fired when visualization is updated (for zoom application).
        /// </summary>
        public event Action OnVisualizationUpdated;

        #endregion

        #region Properties

        /// <summary>
        /// Current visualization mode.
        /// </summary>
        public VisualizationMode CurrentMode => currentMode;

        /// <summary>
        /// Current mode as integer index.
        /// </summary>
        public int CurrentModeIndex => (int)currentMode;

        /// <summary>
        /// Whether current mode is vector-based (supports animated generation).
        /// </summary>
        public bool IsVectorMode => currentMode == VisualizationMode.Vector;

        /// <summary>
        /// The MazeVisualElement used for vector rendering.
        /// </summary>
        public MazeVisualElement MazeVisualElement => mazeVisualElement;

        /// <summary>
        /// The VisualElement used for texture-based rendering.
        /// </summary>
        public VisualElement TextureElement => textureElement;

        #endregion

        #region Constructor

        /// <summary>
        /// Creates a new VisualizationManager.
        /// </summary>
        /// <param name="registry">The visualizer registry to use.</param>
        /// <param name="mazeContainer">Container element for maze display.</param>
        public VisualizationManager(VisualizerRegistry registry, VisualElement mazeContainer)
        {
            this.registry = registry ?? throw new ArgumentNullException(nameof(registry));
            this.mazeContainer = mazeContainer ?? throw new ArgumentNullException(nameof(mazeContainer));

            // Create visual elements
            mazeVisualElement = new MazeVisualElement
            {
                name = "maze-visual",
                Visualizer = registry.VectorVisualizer
            };
            mazeVisualElement.style.minWidth = 100;
            mazeVisualElement.style.minHeight = 100;

            textureElement = new VisualElement { name = "maze-texture" };
            textureElement.style.flexGrow = 0;
            textureElement.style.flexShrink = 0;

            // Initialize with vector view
            mazeContainer.Clear();
            mazeContainer.Add(mazeVisualElement);
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Sets the visualization mode.
        /// </summary>
        /// <param name="mode">The mode to switch to.</param>
        public void SetMode(VisualizationMode mode)
        {
            if (currentMode != mode)
            {
                currentMode = mode;
                OnModeChanged?.Invoke(mode);
            }
        }

        /// <summary>
        /// Sets the visualization mode by index.
        /// </summary>
        /// <param name="index">Mode index (0-2).</param>
        public void SetModeByIndex(int index)
        {
            if (index >= 0 && index <= 2) SetMode((VisualizationMode)index);
        }

        /// <summary>
        /// Visualizes the topology using the current mode.
        /// </summary>
        /// <param name="topology">The topology to visualize.</param>
        public void Visualize(IMazeTopology topology)
        {
            if (topology == null) return;

            switch (currentMode)
            {
                case VisualizationMode.Vector:
                    registry.VectorVisualizer.Visualize(topology);
                    ShowVectorView();
                    break;

                case VisualizationMode.Texture:
                    registry.TextureVisualizer.Visualize(topology);
                    ShowTextureView(registry.TextureVisualizer.MazeTexture);
                    break;

                case VisualizationMode.Isometric:
                    registry.IsometricVisualizer.Visualize(topology);
                    ShowTextureView(registry.IsometricVisualizer.Texture);
                    break;
            }

            OnVisualizationUpdated?.Invoke();
        }

        /// <summary>
        /// Gets the current content size for zoom calculations.
        /// </summary>
        /// <returns>Content size in pixels.</returns>
        public Vector2 GetContentSize()
        {
            if (currentMode == VisualizationMode.Vector && registry.VectorVisualizer != null)
                return registry.VectorVisualizer.MazeSize;
            

            Texture2D texture = GetCurrentTexture();
            if (texture != null) return new Vector2(texture.width, texture.height);
            
            return Vector2.zero;
        }

        /// <summary>
        /// Applies zoom to the current visualization.
        /// </summary>
        /// <param name="zoom">Zoom level to apply.</param>
        public void ApplyZoom(float zoom)
        {
            if (currentMode == VisualizationMode.Vector)
            {
                if (mazeVisualElement != null)
                {
                    mazeVisualElement.Zoom = zoom;
                    mazeVisualElement.MarkDirtyRepaint();
                }
            }
            else
            {
                Texture2D texture = GetCurrentTexture();
                if (texture != null && textureElement != null)
                {
                    textureElement.style.width = texture.width * zoom;
                    textureElement.style.height = texture.height * zoom;
                }
            }
        }

        /// <summary>
        /// Clears all visualizations.
        /// </summary>
        public void ClearAll()
        {
            registry.ClearAll();
            mazeVisualElement?.MarkDirtyRepaint();
        }

        /// <summary>
        /// Shows the vector view (used during animated generation).
        /// </summary>
        public void ShowVectorView()
        {
            mazeContainer.Clear();
            mazeContainer.Add(mazeVisualElement);
            mazeVisualElement.MarkDirtyRepaint();
        }

        /// <summary>
        /// Marks the maze visual element as needing repaint.
        /// </summary>
        public void MarkDirtyRepaint() => mazeVisualElement?.MarkDirtyRepaint();

        #endregion

        #region Private Methods

        private void ShowTextureView(Texture2D texture)
        {
            if (texture == null)
            {
                Debug.LogWarning("[VisualizationManager] Texture is null!");
                return;
            }

            mazeContainer.Clear();
            mazeContainer.Add(textureElement);

            textureElement.style.backgroundImage = new StyleBackground(texture);
            textureElement.style.width = texture.width;
            textureElement.style.height = texture.height;
            textureElement.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));

            Debug.Log($"[VisualizationManager] Showing {texture.width}x{texture.height} texture");
        }

        private Texture2D GetCurrentTexture()
        {
            return currentMode switch
            {
                VisualizationMode.Texture => registry.TextureVisualizer?.MazeTexture,
                VisualizationMode.Isometric => registry.IsometricVisualizer?.Texture,
                _ => null
            };
        }

        #endregion
    }
}
