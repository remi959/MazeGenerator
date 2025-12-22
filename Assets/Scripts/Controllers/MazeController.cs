using System.Collections.Generic;
using System.Collections;
using Assets.Scripts.Algorithms;
using Assets.Scripts.Core;
using Assets.Scripts.Data;
using Assets.Scripts.Shared.Enums;
using Assets.Scripts.Shared.Interfaces;
using Assets.Scripts.Topologies;
using Assets.Scripts.Visualization;
using UnityEngine;

namespace Assets.Scripts.Controllers
{
    [RequireComponent(typeof(VisualizerRegistry))]
    /// <summary>
    /// Main controller for maze generation.
    /// Orchestrates topology creation and algorithm execution.
    /// 
    /// Supported Topologies:
    /// - Rectangular: Standard grid of square cells
    /// - Hexagonal: Grid of hexagonal cells
    /// - Triangular: Grid of alternating up/down triangles
    /// </summary>
    public class MazeController : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Settings")]
        [SerializeField] private MazeSettings settings = new();
        [SerializeField] private TopologyType topologyType = TopologyType.Rectangular;
        [SerializeField] private AlgorithmType algorithmType = AlgorithmType.RecursiveBacktracker;

        #endregion

        #region Private Fields

        private Dictionary<TopologyType, System.Func<IMazeTopology>> topologyFactories;
        private Dictionary<AlgorithmType, AlgorithmBase> algorithms;
        private IMazeTopology currentTopology;
        private AlgorithmBase currentAlgorithm;

        private Coroutine generationCoroutine;
        private bool skipRequested;
        private MazeStep lastStep;

        // Visualizer registry - manages all visualizer components
        private VisualizerRegistry visualizerRegistry;

        public bool IsGenerating { get; private set; }

        /// <summary>
        /// The most recent step during step-wise generation.
        /// Used to highlight cells during visualization.
        /// </summary>
        public MazeStep LastStep => lastStep;

        #endregion

        #region Properties

        /// <summary>
        /// Current maze generation settings.
        /// </summary>
        public MazeSettings Settings => settings;

        /// <summary>
        /// Currently selected topology type.
        /// </summary>
        public TopologyType CurrentTopologyType => topologyType;

        /// <summary>
        /// Currently selected algorithm type.
        /// </summary>
        public AlgorithmType CurrentAlgorithmType => algorithmType;

        /// <summary>
        /// The current maze topology (after generation).
        /// </summary>
        public IMazeTopology CurrentTopology => currentTopology;

        /// <summary>
        /// Registry providing access to all visualizer instances.
        /// </summary>
        public VisualizerRegistry VisualizerRegistry => visualizerRegistry;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            InitializeTopologyFactories();
            InitializeAlgorithms();
            InitializeVisualizerRegistry();
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Generates a new maze with current settings.
        /// Does not visualize - call Visualize separately or use a UIController.
        /// </summary>
        /// <returns>True if generation was successful.</returns>
        public bool GenerateMaze()
        {
            if (!ValidateSettings()) return false;

            // Create topology
            currentTopology = CreateTopology();
            if (currentTopology == null) return false;

            // Run algorithm
            ExecuteAlgorithm();

            return true;
        }

        /// <summary>
        /// Starts step-wise generation at a user-controlled speed (steps per second).
        /// </summary>
        public bool StartGenerateMazeStepwiseSpeed(float stepsPerSecond, int maxStepsPerFrame, System.Action onProgress, System.Action onComplete)
        {
            stepsPerSecond = Mathf.Max(1f, stepsPerSecond);
            maxStepsPerFrame = Mathf.Clamp(maxStepsPerFrame, 1, 1000000);

            if (!ValidateSettings()) return false;

            if (generationCoroutine != null)
            {
                StopCoroutine(generationCoroutine);
                generationCoroutine = null;
            }

            skipRequested = false;
            IsGenerating = true;

            currentTopology = CreateTopology();
            if (currentTopology == null)
            {
                IsGenerating = false;
                return false;
            }

            if (!algorithms.TryGetValue(algorithmType, out currentAlgorithm) || currentAlgorithm == null)
            {
                Debug.LogError($"[MazeController] No algorithm found: {algorithmType}");
                IsGenerating = false;
                return false;
            }

            generationCoroutine = StartCoroutine(GenerateMazeStepwiseCoroutine(stepsPerSecond, maxStepsPerFrame, onProgress, onComplete));
            return true;
        }

        public void RequestSkipGeneration() => skipRequested = true;

        /// <summary>
        /// Sets the maze width.
        /// </summary>
        /// <param name="width">New width value (will be clamped to valid range).</param>
        public void SetWidth(int width) => settings.Width = width;

        /// <summary>
        /// Sets the maze height.
        /// </summary>
        /// <param name="height">New height value (will be clamped to valid range).</param>
        public void SetHeight(int height) => settings.Height = height;

        /// <summary>
        /// Sets the random seed for maze generation.
        /// Use -1 for random seed each generation.
        /// </summary>
        /// <param name="seed">Seed value.</param>
        public void SetSeed(int seed) => settings.Seed = seed;

        /// <summary>
        /// Sets the topology type for maze generation.
        /// </summary>
        /// <param name="type">Topology type to use.</param>
        public void SetTopologyType(TopologyType type)
        {
            if (topologyFactories.ContainsKey(type)) topologyType = type;
            else Debug.LogWarning($"[MazeController] Topology type {type} not available!");
        }

        /// <summary>
        /// Sets the algorithm type for maze generation.
        /// </summary>
        /// <param name="type">Algorithm type to use.</param>
        public void SetAlgorithmType(AlgorithmType type)
        {
            if (algorithms.ContainsKey(type)) algorithmType = type;
            else Debug.LogWarning($"[MazeController] Algorithm type {type} not available!");
        }

        /// <summary>
        /// Clears the current topology.
        /// </summary>
        public void ClearMaze() => currentTopology = null;

        #endregion

        #region Private Methods

        /// <summary>
        /// Initializes the visualizer registry.
        /// </summary>
        private void InitializeVisualizerRegistry()
        {
            // Enforced through require component
            visualizerRegistry = GetComponent<VisualizerRegistry>();
            
            // Ensure registry is initialized
            visualizerRegistry.Initialize();
        }

        /// <summary>
        /// Validates current settings before generation.
        /// </summary>
        /// <returns>True if settings are valid.</returns>
        private bool ValidateSettings()
        {
            if (!settings.IsValid())
            {
                Debug.LogError($"[MazeController] Invalid settings! " + $"Size must be between {MazeSettings.MIN_SIZE} and {MazeSettings.MAX_SIZE}");
                return false;
            }

            return true;
        }

        /// <summary>
        /// Creates a topology instance based on current settings.
        /// </summary>
        /// <returns>Initialized topology, or null on failure.</returns>
        private IMazeTopology CreateTopology()
        {
            if (!topologyFactories.TryGetValue(topologyType, out var factory))
            {
                Debug.LogError($"[MazeController] No factory for topology type: {topologyType}");
                return null;
            }

            var topology = factory();
            topology.Initialize(settings);
            return topology;
        }

        /// <summary>
        /// Executes the selected algorithm on the current topology.
        /// </summary>
        private void ExecuteAlgorithm()
        {
            if (!algorithms.TryGetValue(algorithmType, out currentAlgorithm))
            {
                Debug.LogError($"[MazeController] No algorithm found: {algorithmType}");
                return;
            }

            currentAlgorithm.Generate(currentTopology, settings);
        }

        private IEnumerator GenerateMazeStepwiseCoroutine(float stepsPerSecond, int maxStepsPerFrame, System.Action onProgress, System.Action onComplete)
        {
            var steps = currentAlgorithm.GenerateSteps(currentTopology, settings).GetEnumerator();

            float stepBudget = 0f;

            while (true)
            {
                if (skipRequested)
                {
                    while (steps.MoveNext()) { }
                    break;
                }

                stepBudget += stepsPerSecond * Time.deltaTime;
                int stepsThisFrame = Mathf.Min(maxStepsPerFrame, Mathf.FloorToInt(stepBudget));

                if (stepsThisFrame > 0)
                {
                    stepBudget -= stepsThisFrame;

                    int i = 0;
                    for (; i < stepsThisFrame; i++)
                    {
                        if (!steps.MoveNext())
                            break;
                        lastStep = steps.Current;
                    }

                    if (i > 0) onProgress?.Invoke();

                    if (i < stepsThisFrame)
                        break; // completed
                }

                yield return null;
            }

            onProgress?.Invoke();

            IsGenerating = false;
            skipRequested = false;

            if (generationCoroutine != null) generationCoroutine = null;

            onComplete?.Invoke();
        }

        /// <summary>
        /// Initializes the topology factory dictionary.
        /// </summary>
        private void InitializeTopologyFactories()
        {
            topologyFactories = new Dictionary<TopologyType, System.Func<IMazeTopology>>
            {
                { TopologyType.Rectangular, () => new RectangularTopology() },
                { TopologyType.Hexagonal, () => new HexagonalTopology() },
                { TopologyType.Triangular, () => new TriangularTopology() },
            };
        }

        /// <summary>
        /// Initializes the algorithm dictionary.
        /// </summary>
        private void InitializeAlgorithms()
        {
            algorithms = new Dictionary<AlgorithmType, AlgorithmBase>
            {
                { AlgorithmType.RecursiveBacktracker, new RecursiveBacktracker() },
                { AlgorithmType.Prims, new PrimsAlgorithm() },
                { AlgorithmType.HuntAndKill, new HuntAndKillAlgorithm() },
            };
        }

        #endregion
    }
}