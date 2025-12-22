using UnityEngine;

namespace Assets.Scripts.Visualization
{
    /// <summary>
    /// Centralized registry for maze visualizers.
    /// Manages visualizer lifecycle and provides typed access to visualizer instances.
    /// </summary>
    public class VisualizerRegistry : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Visualizer References")]
        [Tooltip("If true, visualizers will be auto-added if not present on this GameObject")]
        [SerializeField] private bool ensureVisualizersOnAwake = true;

        #endregion

        #region Private Fields

        private VectorMazeVisualizer vectorVisualizer;
        private TextureMazeVisualizer textureVisualizer;
        private IsometricMazeVisualizer isometricVisualizer;

        private bool isInitialized;

        #endregion

        #region Properties

        /// <summary>
        /// Vector-based maze visualizer for smooth 2D rendering.
        /// </summary>
        public VectorMazeVisualizer VectorVisualizer => vectorVisualizer;

        /// <summary>
        /// Texture-based maze visualizer for fast 2D pixel rendering.
        /// </summary>
        public TextureMazeVisualizer TextureVisualizer => textureVisualizer;

        /// <summary>
        /// Isometric maze visualizer for 2.5D view.
        /// </summary>
        public IsometricMazeVisualizer IsometricVisualizer => isometricVisualizer;

        /// <summary>
        /// Whether the registry has been initialized.
        /// </summary>
        public bool IsInitialized => isInitialized;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (ensureVisualizersOnAwake) Initialize();
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Initializes all visualizers, adding components if they don't exist.
        /// Safe to call multiple times - will only initialize once.
        /// </summary>
        public void Initialize()
        {
            if (isInitialized) return;

            vectorVisualizer = GetOrAddComponent<VectorMazeVisualizer>();
            textureVisualizer = GetOrAddComponent<TextureMazeVisualizer>();
            isometricVisualizer = GetOrAddComponent<IsometricMazeVisualizer>();

            isInitialized = true;
            Debug.Log("[VisualizerRegistry] All visualizers initialized");
        }

        /// <summary>
        /// Clears all visualizer outputs.
        /// </summary>
        public void ClearAll()
        {
            if (vectorVisualizer != null) vectorVisualizer.Clear();
            if (textureVisualizer != null) textureVisualizer.Clear();
            if (isometricVisualizer != null) isometricVisualizer.Clear();
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Gets an existing component or adds a new one.
        /// All GetComponent calls happen during initialization (Awake), not at runtime.
        /// </summary>
        private T GetOrAddComponent<T>() where T : Component
        {
            T component = GetComponent<T>();
            
            if (component == null)
            {
                component = gameObject.AddComponent<T>();
                Debug.Log($"[VisualizerRegistry] Added {typeof(T).Name} component");
            }
            
            return component;
        }

        #endregion
    }
}
