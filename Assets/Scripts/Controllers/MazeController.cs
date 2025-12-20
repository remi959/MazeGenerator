using System.Collections.Generic;
using System.Collections;
using System.Linq;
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
    /// <summary>
    /// Main controller for maze generation.
    /// Orchestrates topology creation, algorithm execution, and visualizer management.
    /// 
    /// Supported Topologies:
    /// - Rectangular: Standard grid of square cells
    /// - Hexagonal: Grid of hexagonal cells (pointy-top)
    /// - Triangular: Grid of alternating up/down triangles
    /// 
    /// Manages Visualizers:
    /// - VectorMazeVisualizer: Smooth 2D vector rendering
    /// - TextureMazeVisualizer: Fast 2D texture rendering
    /// - Mesh3DMazeVisualizer: 3D walkable geometry
    /// - IsometricMazeVisualizer: 2.5D isometric view
    /// </summary>
    public class MazeController : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Settings")]
        [SerializeField] private MazeSettings settings = new();
        [SerializeField] private TopologyType topologyType = TopologyType.Rectangular;
        [SerializeField] private AlgorithmType algorithmType = AlgorithmType.RecursiveBacktracker;

        [Header("Visualizer Setup")]
        [Tooltip("Automatically ensure all visualizers are attached")]
        [SerializeField] private bool ensureVisualizersOnAwake = true;

        #endregion

        #region Private Fields

        private Dictionary<TopologyType, System.Func<IMazeTopology>> topologyFactories;
        private Dictionary<AlgorithmType, AlgorithmBase> algorithms;
        private IMazeTopology currentTopology;
        private AlgorithmBase currentAlgorithm;

        private Coroutine generationCoroutine;
        private bool skipRequested;

        public bool IsGenerating { get; private set; }

        // Cached visualizer references
        private VectorMazeVisualizer vectorVisualizer;
        private TextureMazeVisualizer textureVisualizer;
        private Mesh3DMazeVisualizer mesh3DVisualizer;
        private IsometricMazeVisualizer isometricVisualizer;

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
        /// Cached VectorMazeVisualizer (available after Awake if ensureVisualizersOnAwake is true).
        /// </summary>
        public VectorMazeVisualizer VectorVisualizer => vectorVisualizer;

        /// <summary>
        /// Cached TextureMazeVisualizer (available after Awake if ensureVisualizersOnAwake is true).
        /// </summary>
        public TextureMazeVisualizer TextureVisualizer => textureVisualizer;

        /// <summary>
        /// Cached Mesh3DMazeVisualizer (available after Awake if ensureVisualizersOnAwake is true).
        /// </summary>
        public Mesh3DMazeVisualizer Mesh3DVisualizer => mesh3DVisualizer;

        /// <summary>
        /// Cached IsometricMazeVisualizer (available after Awake if ensureVisualizersOnAwake is true).
        /// </summary>
        public IsometricMazeVisualizer IsometricVisualizer => isometricVisualizer;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            InitializeTopologyFactories();
            InitializeAlgorithms();

            if (ensureVisualizersOnAwake) EnsureVisualizers();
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

#if UNITY_EDITOR
            if (topologyType == TopologyType.Hexagonal)
                LogMazeDiagnostics(currentTopology);
#endif

            Debug.Log($"[MazeController] Generated {settings.Width}x{settings.Height} " +
                      $"{topologyType} maze using {algorithmType}");

            return true;
        }

        /// <summary>
        /// Starts step-wise generation suitable for visualization.
        /// Intended for Vector visualization updates (caller decides how to render each batch).
        /// </summary>
        public bool StartGenerateMazeStepwise(int stepsPerFrame, System.Action onProgress, System.Action onComplete)
        {
            stepsPerFrame = Mathf.Max(1, stepsPerFrame);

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

            generationCoroutine = StartCoroutine(GenerateMazeStepwiseCoroutine(stepsPerFrame, onProgress, onComplete));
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

            generationCoroutine = StartCoroutine(GenerateMazeStepwiseSpeedCoroutine(stepsPerSecond, maxStepsPerFrame, onProgress, onComplete));
            return true;
        }

        public void RequestSkipGeneration()
        {
            skipRequested = true;
        }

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
            if (topologyFactories.ContainsKey(type))
            {
                topologyType = type;
            }
            else
            {
                Debug.LogWarning($"[MazeController] Topology type {type} not available!");
            }
        }

        /// <summary>
        /// Sets the algorithm type for maze generation.
        /// </summary>
        /// <param name="type">Algorithm type to use.</param>
        public void SetAlgorithmType(AlgorithmType type)
        {
            if (algorithms.ContainsKey(type))
            {
                algorithmType = type;
            }
            else
            {
                Debug.LogWarning($"[MazeController] Algorithm type {type} not available!");
            }
        }

        /// <summary>
        /// Clears the current topology.
        /// </summary>
        public void ClearMaze()
        {
            currentTopology = null;
        }

        /// <summary>
        /// Gets a visualizer component of the specified type.
        /// If the visualizer doesn't exist, it will be added automatically.
        /// </summary>
        /// <typeparam name="T">Type of visualizer to get.</typeparam>
        /// <returns>The visualizer component, or null if it couldn't be added.</returns>
        public T GetVisualizer<T>() where T : Component, IMazeVisualizer
        {
            // Try to get existing component
            T visualizer = GetComponent<T>();

            // If not found, add it
            if (visualizer == null)
            {
                visualizer = gameObject.AddComponent<T>();
                Debug.Log($"[MazeController] Added {typeof(T).Name} component");
            }

            return visualizer;
        }

        /// <summary>
        /// Ensures all standard visualizers are attached to this GameObject.
        /// Call this if you want to guarantee all visualizers are available.
        /// </summary>
        public void EnsureVisualizers()
        {
            // Get or add each visualizer type
            vectorVisualizer = GetVisualizer<VectorMazeVisualizer>();
            textureVisualizer = GetVisualizer<TextureMazeVisualizer>();
            mesh3DVisualizer = GetVisualizer<Mesh3DMazeVisualizer>();
            isometricVisualizer = GetVisualizer<IsometricMazeVisualizer>();

            Debug.Log("[MazeController] All visualizers ensured");
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Validates current settings before generation.
        /// </summary>
        /// <returns>True if settings are valid.</returns>
        private bool ValidateSettings()
        {
            if (!settings.IsValid())
            {
                Debug.LogError($"[MazeController] Invalid settings! " +
                               $"Size must be between {MazeSettings.MIN_SIZE} and {MazeSettings.MAX_SIZE}");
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

        private IEnumerator GenerateMazeStepwiseCoroutine(int stepsPerFrame, System.Action onProgress, System.Action onComplete)
        {
            var steps = currentAlgorithm.GenerateSteps(currentTopology, settings).GetEnumerator();

            int stepsSinceLastProgress = 0;

            while (true)
            {
                if (skipRequested)
                {
                    while (steps.MoveNext()) { }
                    break;
                }

                int i = 0;
                for (; i < stepsPerFrame; i++)
                {
                    if (!steps.MoveNext())
                        break;
                }

                stepsSinceLastProgress += i;
                if (stepsSinceLastProgress > 0)
                {
                    stepsSinceLastProgress = 0;
                    onProgress?.Invoke();
                }

                if (i < stepsPerFrame)
                    break; // completed

                yield return null;
            }

            onProgress?.Invoke();

            IsGenerating = false;
            skipRequested = false;

            if (generationCoroutine != null) generationCoroutine = null;

            onComplete?.Invoke();
        }

        private IEnumerator GenerateMazeStepwiseSpeedCoroutine(float stepsPerSecond, int maxStepsPerFrame, System.Action onProgress, System.Action onComplete)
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
                    }

                    if (i > 0)
                        onProgress?.Invoke();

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
                // Add more algorithms as they are implemented:
                // { AlgorithmType.Kruskals, new KruskalsAlgorithm() },
            };
        }

        #endregion

#if UNITY_EDITOR
        private void LogMazeDiagnostics(IMazeTopology topology)
        {
            var cells = topology.Cells.ToList();
            int total = cells.Count;
            int visited = cells.Count(c => c.Visited);

            int neighborReach = CountReachable(cells[0], c => c.Neighbors);
            int linkReach = CountReachable(cells[0], c => c.Links);

            int isolatedLinks = cells.Count(c => !c.Links.Any());
            int totalDirectedLinks = cells.Sum(c => c.Links.Count());
            int undirectedEdges = totalDirectedLinks / 2;

            int oneWayLinks = 0;
            int zeroNeighborCells = 0;
            int duplicateNeighborSlots = 0;

            foreach (var cell in cells)
            {
                var uniq = new HashSet<CellBase>();
                for (int dir = 0; dir < cell.EdgeCount; dir++)
                {
                    var n = cell.GetNeighbor(dir);
                    if (n == null) continue;
                    if (!uniq.Add(n)) duplicateNeighborSlots++;
                }

                if (!cell.Neighbors.Any()) zeroNeighborCells++;

                foreach (var linked in cell.Links)
                    if (linked != null && !linked.IsLinkedTo(cell))
                        oneWayLinks++;
            }

            Debug.Log($"[MazeDiagnostics] cells={total} visited={visited}/{total} " +
                      $"neighborReach={neighborReach}/{total} linkReach={linkReach}/{total} " +
                      $"edges={undirectedEdges} isolatedLinks={isolatedLinks} " +
                      $"oneWayLinks={oneWayLinks} zeroNeighborCells={zeroNeighborCells} dupNeighborSlots={duplicateNeighborSlots}");
        }

        private static int CountReachable(CellBase start, System.Func<CellBase, IEnumerable<CellBase>> next)
        {
            var seen = new HashSet<CellBase>();
            var stack = new Stack<CellBase>();
            seen.Add(start);
            stack.Push(start);

            while (stack.Count > 0)
            {
                var c = stack.Pop();
                foreach (var n in next(c))
                {
                    if (n == null) continue;
                    if (seen.Add(n)) stack.Push(n);
                }
            }

            return seen.Count;
        }
#endif
    }
}