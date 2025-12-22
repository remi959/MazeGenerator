using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Assets.Scripts.Controllers;
using Assets.Scripts.Data;
using Assets.Scripts.Shared.Enums;
using Assets.Scripts.Shared.Helpers;

namespace Assets.Scripts.UI
{
    /// <summary>
    /// UI Controller for maze generation and visualization selection.
    /// 
    /// Responsibilities (after refactoring):
    /// - UI element binding and event handling
    /// - Coordinating between MazeController, ZoomController, and VisualizationManager
    /// - Safe area management
    /// 
    /// Delegates to:
    /// - ZoomController: All zoom state and calculations
    /// - VisualizationManager: Visualizer switching and rendering
    /// - VisualizerRegistry: Visualizer lifecycle (via MazeController)
    /// </summary>
    public class UIController : MonoBehaviour
    {
        #region Constants

        private const float MOUSE_WHEEL_ZOOM_SENSITIVITY = 0.1f;
        private const float FALLBACK_DPI_REFERENCE = 96f;

        #endregion

        #region Serialized Fields

        [Header("References")]
        [SerializeField] private UIDocument uiDocument;
        [SerializeField] private MazeController mazeController;

        [Header("Settings")]
        [SerializeField] private bool generateOnStart = false;

        [Header("Zoom Settings")]
        [SerializeField] private ZoomController zoomController = new();

        [Header("Generation Animation (Vector)")]
        [Tooltip("How many carve steps to apply per second (vector animation speed).")]
        [SerializeField] private int vectorStepsPerSecondDefault = 100;

        [SerializeField] private int vectorMaxStepsPerFrame = 5000;

        [Tooltip("How often the vector view redraws during generation (lower = faster on large mazes).")]
        [SerializeField] private float vectorRenderUpdatesPerSecond = 20f;

        #endregion

        #region Private Fields

        // UI Elements
        private VisualElement root;
        private IntegerField widthField;
        private IntegerField heightField;
        private SliderInt sizeSlider;
        private SliderInt speedSlider;
        private Label speedValueLabel;
        private DropdownField algorithmDropdown;
        private DropdownField topologyDropdown;
        private DropdownField visualizerDropdown;
        private DropdownField colorModeDropdown;
        private IntegerField seedField;
        private Button generateButton;
        private Button skipButton;
        private Button clearButton;
        private Label statusLabel;
        private Label infoLabel;
        private ScrollView mazeScrollView;
        private VisualElement mazeContainer;
        private Button zoomInButton;
        private Button zoomOutButton;
        private Button zoomResetButton;
        private Button zoomFitButton;
        private Label zoomLabel;
        private Button settingsToggleButton;

        // Managers
        private VisualizationManager visualizationManager;

        // State
        private int vectorStepsPerSecond;
        private bool settingsVisible = true;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;
        private float lastVectorRenderTime;

        // Dropdown options with type mappings
        private List<string> algorithmOptions;
        private List<AlgorithmType> algorithmTypeOptions;
        private Dictionary<string, TopologyType> topologyTypeMap;
        private Dictionary<string, HighlightColorMode> colorModeMap;
        private List<string> visualizerOptions;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            ValidateRequiredReferences();
        }

        private void OnEnable()
        {
            if (uiDocument == null)
            {
                Debug.LogError("[UIController] UIDocument reference is not assigned!");
                return;
            }

            root = uiDocument.rootVisualElement;
            root.schedule.Execute(SetupUI).StartingIn(0);
        }

        private void Update()
        {
            if (root == null) return;

            // Keep safe area padding up-to-date (rotation, notch, etc.)
            if (Screen.safeArea != lastSafeArea || Screen.width != lastScreenSize.x || Screen.height != lastScreenSize.y)
                ApplySafeArea();
        }

        private void OnDisable()
        {
            UnregisterCallbacks();
            
            // Unsubscribe from zoom events
            if (zoomController != null) zoomController.OnZoomChanged -= OnZoomChanged;
        }

        #endregion

        #region Setup

        private void SetupUI()
        {
            QueryUIElements();
            InitializeVisualizationManager();
            SetupDropdowns();
            RegisterCallbacks();
            SetDefaultValues();

            ApplySafeArea();

            if (generateOnStart) GenerateMaze();
        }

        /// <summary>
        /// Validates that required serialized references are assigned.
        /// Logs errors for missing references to aid debugging.
        /// </summary>
        private void ValidateRequiredReferences()
        {
            if (uiDocument == null) Debug.LogError($"[{nameof(UIController)}] {nameof(uiDocument)} is not assigned!");
            
            if (mazeController == null) Debug.LogError($"[{nameof(UIController)}] {nameof(mazeController)} is not assigned!");
        }

        private void InitializeVisualizationManager()
        {
            if (mazeContainer == null)
            {
                Debug.LogError("[UIController] Maze container not found!");
                return;
            }

            // Create visualization manager with the registry from MazeController
            visualizationManager = new VisualizationManager(
                mazeController.VisualizerRegistry,
                mazeContainer
            );

            // Subscribe to zoom changes
            zoomController.OnZoomChanged += OnZoomChanged;
        }

        private void QueryUIElements()
        {
            widthField = root.Q<IntegerField>(Strings.WIDTH_FIELD);
            heightField = root.Q<IntegerField>(Strings.HEIGHT_FIELD);
            sizeSlider = root.Q<SliderInt>(Strings.SIZE_SLIDER);
            speedSlider = root.Q<SliderInt>(Strings.SPEED_SLIDER);
            speedValueLabel = root.Q<Label>(Strings.SPEED_VALUE_LABEL);
            algorithmDropdown = root.Q<DropdownField>(Strings.ALGORITHM_DROPDOWN);
            topologyDropdown = root.Q<DropdownField>(Strings.TOPOLOGY_DROPDOWN);
            visualizerDropdown = root.Q<DropdownField>(Strings.VISUALIZER_DROPDOWN);
            seedField = root.Q<IntegerField>(Strings.SEED_FIELD);
            generateButton = root.Q<Button>(Strings.GENERATE_BUTTON);
            skipButton = root.Q<Button>(Strings.SKIP_BUTTON);
            clearButton = root.Q<Button>(Strings.CLEAR_BUTTON);
            statusLabel = root.Q<Label>(Strings.STATUS_LABEL);
            infoLabel = root.Q<Label>(Strings.INFO_LABEL);
            mazeScrollView = root.Q<ScrollView>(Strings.MAZE_SCROLL_VIEW);
            mazeContainer = root.Q<VisualElement>(Strings.MAZE_CONTAINER);

            zoomInButton = root.Q<Button>(Strings.ZOOM_IN_BUTTON);
            zoomOutButton = root.Q<Button>(Strings.ZOOM_OUT_BUTTON);
            zoomResetButton = root.Q<Button>(Strings.ZOOM_RESET_BUTTON);
            zoomFitButton = root.Q<Button>(Strings.ZOOM_FIT_BUTTON);
            zoomLabel = root.Q<Label>(Strings.ZOOM_LABEL);
            settingsToggleButton = root.Q<Button>(Strings.SETTINGS_TOGGLE_BUTTON);
            colorModeDropdown = root.Q<DropdownField>(Strings.COLOR_MODE_DROPDOWN);
        }

        private void SetupDropdowns()
        {
            algorithmOptions = new List<string>
            {
                "Recursive Backtracker",
                "Prim's Algorithm",
                "Hunt-and-Kill"
            };

            algorithmTypeOptions = new List<AlgorithmType>
            {
                AlgorithmType.RecursiveBacktracker,
                AlgorithmType.Prims,
                AlgorithmType.HuntAndKill
            };
            if (algorithmDropdown != null)
            {
                algorithmDropdown.choices = algorithmOptions;
                algorithmDropdown.index = 0;
            }

            // Topology dropdown with dictionary mapping
            topologyTypeMap = new Dictionary<string, TopologyType>
            {
                { "Rectangular", TopologyType.Rectangular },
                { "Hexagonal", TopologyType.Hexagonal },
                { "Triangular", TopologyType.Triangular }
            };
            if (topologyDropdown != null)
            {
                topologyDropdown.choices = new List<string>(topologyTypeMap.Keys);
                topologyDropdown.index = 0;
            }

            visualizerOptions = new List<string> { "Vector (Smooth)", "Texture (Pixel)", "Isometric (3D)" };
            if (visualizerDropdown != null)
            {
                visualizerDropdown.choices = visualizerOptions;
                visualizerDropdown.index = 0;
            }

            // Color mode dropdown with dictionary mapping (5.3 fix)
            colorModeMap = new Dictionary<string, HighlightColorMode>
            {
                { "Solid (Green)", HighlightColorMode.Solid },
                { "Rainbow", HighlightColorMode.Rainbow },
                { "Heat Map", HighlightColorMode.Heat },
                { "Ocean", HighlightColorMode.Ocean },
                { "Neon", HighlightColorMode.Neon },
                { "Grayscale", HighlightColorMode.Grayscale }
            };
            if (colorModeDropdown != null)
            {
                colorModeDropdown.choices = new List<string>(colorModeMap.Keys);
                colorModeDropdown.index = 0;
            }
        }

        private void RegisterCallbacks()
        {
            generateButton?.RegisterCallback<ClickEvent>(OnGenerateClicked);
            skipButton?.RegisterCallback<ClickEvent>(OnSkipClicked);
            clearButton?.RegisterCallback<ClickEvent>(OnClearClicked);
            widthField?.RegisterValueChangedCallback(OnWidthChanged);
            heightField?.RegisterValueChangedCallback(OnHeightChanged);
            seedField?.RegisterValueChangedCallback(OnSeedChanged);
            sizeSlider?.RegisterValueChangedCallback(OnSizeSliderChanged);
            speedSlider?.RegisterValueChangedCallback(OnSpeedChanged);
            algorithmDropdown?.RegisterValueChangedCallback(OnAlgorithmChanged);
            topologyDropdown?.RegisterValueChangedCallback(OnTopologyChanged);
            visualizerDropdown?.RegisterValueChangedCallback(OnVisualizerChanged);
            colorModeDropdown?.RegisterValueChangedCallback(OnColorModeChanged);

            zoomInButton?.RegisterCallback<ClickEvent>(OnZoomInClicked);
            zoomOutButton?.RegisterCallback<ClickEvent>(OnZoomOutClicked);
            zoomResetButton?.RegisterCallback<ClickEvent>(OnZoomResetClicked);
            zoomFitButton?.RegisterCallback<ClickEvent>(OnZoomFitClicked);

            settingsToggleButton?.RegisterCallback<ClickEvent>(OnToggleSettingsClicked);

            mazeScrollView?.RegisterCallback<WheelEvent>(OnMouseWheel);
        }

        private void UnregisterCallbacks()
        {
            generateButton?.UnregisterCallback<ClickEvent>(OnGenerateClicked);
            skipButton?.UnregisterCallback<ClickEvent>(OnSkipClicked);
            clearButton?.UnregisterCallback<ClickEvent>(OnClearClicked);
            widthField?.UnregisterValueChangedCallback(OnWidthChanged);
            heightField?.UnregisterValueChangedCallback(OnHeightChanged);
            seedField?.UnregisterValueChangedCallback(OnSeedChanged);
            sizeSlider?.UnregisterValueChangedCallback(OnSizeSliderChanged);
            speedSlider?.UnregisterValueChangedCallback(OnSpeedChanged);
            algorithmDropdown?.UnregisterValueChangedCallback(OnAlgorithmChanged);
            topologyDropdown?.UnregisterValueChangedCallback(OnTopologyChanged);
            visualizerDropdown?.UnregisterValueChangedCallback(OnVisualizerChanged);
            colorModeDropdown?.UnregisterValueChangedCallback(OnColorModeChanged);

            zoomInButton?.UnregisterCallback<ClickEvent>(OnZoomInClicked);
            zoomOutButton?.UnregisterCallback<ClickEvent>(OnZoomOutClicked);
            zoomResetButton?.UnregisterCallback<ClickEvent>(OnZoomResetClicked);
            zoomFitButton?.UnregisterCallback<ClickEvent>(OnZoomFitClicked);

            settingsToggleButton?.UnregisterCallback<ClickEvent>(OnToggleSettingsClicked);

            mazeScrollView?.UnregisterCallback<WheelEvent>(OnMouseWheel);
        }

        private void SetDefaultValues()
        {
            if (mazeController == null) return;

            var settings = mazeController.Settings;
            if (widthField != null) widthField.value = settings.Width;
            if (heightField != null) heightField.value = settings.Height;
            if (sizeSlider != null) sizeSlider.value = settings.Width;
            if (seedField != null) seedField.value = settings.Seed;

            if (speedSlider != null)
            {
                speedSlider.value = vectorStepsPerSecondDefault;
                vectorStepsPerSecond = speedSlider.value;
            }
            else vectorStepsPerSecond = vectorStepsPerSecondDefault;
            
            UpdateSpeedLabel();

            skipButton?.SetEnabled(false);

            SetSettingsVisible(true, animate: false);

            UpdateZoomLabel();
            UpdateStatus(Strings.READY_STATUS);
        }

        #endregion

        #region Event Handlers

        private void OnGenerateClicked(ClickEvent evt) => GenerateMaze();

        private void OnSkipClicked(ClickEvent evt)
        {
            if (mazeController == null) return;
            if (!mazeController.IsGenerating) return;

            UpdateStatus(Strings.SKIP_STATUS);
            mazeController.RequestSkipGeneration();
        }

        private void OnClearClicked(ClickEvent evt) => ClearMaze();

        private void OnSeedChanged(ChangeEvent<int> evt)
        {
            if (mazeController == null) return;
            mazeController.SetSeed(evt.newValue);
        }

        private void OnZoomInClicked(ClickEvent evt) => zoomController.ZoomIn();

        private void OnZoomOutClicked(ClickEvent evt) => zoomController.ZoomOut();

        private void OnZoomResetClicked(ClickEvent evt) => zoomController.ResetZoom();

        private void OnZoomFitClicked(ClickEvent evt) => FitToView();

        private void OnZoomChanged(float newZoom)
        {
            visualizationManager?.ApplyZoom(newZoom);
            UpdateZoomLabel();
        }

        private void OnToggleSettingsClicked(ClickEvent evt) => SetSettingsVisible(!settingsVisible, animate: true);

        private void SetSettingsVisible(bool visible, bool animate)
        {
            settingsVisible = visible;

            // If we don't want animation (e.g., first layout), temporarily disable transitions.
            if (!animate && root != null) root.style.transitionDuration = new List<TimeValue> { new(0f) };
            
            root?.EnableInClassList(Strings.SETTINGS_HIDDEN_CLASS, !settingsVisible);
            if (settingsToggleButton != null) settingsToggleButton.text = settingsVisible ? "Hide" : "Settings";

            visualizationManager?.ApplyZoom(zoomController.CurrentZoom);

            // Restore default transitions if animation was disabled.
            if (!animate && root != null) root.style.transitionDuration = StyleKeyword.Null;
        }

        private void ApplySafeArea()
        {
            lastSafeArea = Screen.safeArea;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);

            // UI Toolkit uses scaled points, not raw screen pixels.
            // We need to convert screen coordinates to panel coordinates.
            float pixelsPerPoint = GetPanelPixelsPerPoint();

            // Calculate safe area margins in panel points
            float left = lastSafeArea.x / pixelsPerPoint;
            float right = (Screen.width - lastSafeArea.xMax) / pixelsPerPoint;
            float top = (Screen.height - lastSafeArea.yMax) / pixelsPerPoint;
            float bottom = lastSafeArea.y / pixelsPerPoint;

            // The UIDocument's rootVisualElement is the container for our UXML content.
            // We need to configure it to fill the screen and apply safe area as padding.
            // Our UXML "root" element will then flex to fill the padded area.
            root.style.position = Position.Absolute;
            root.style.left = 0;
            root.style.top = 0;
            root.style.right = 0;
            root.style.bottom = 0;
            root.style.paddingLeft = left;
            root.style.paddingRight = right;
            root.style.paddingTop = top;
            root.style.paddingBottom = bottom;
            
            // Ensure the container uses flex layout so children respect padding
            root.style.display = DisplayStyle.Flex;
            root.style.flexDirection = FlexDirection.Row;
        }

        /// <summary>
        /// Gets the pixels-per-point scaling factor for the UI panel.
        /// This accounts for screen DPI and panel scale settings.
        /// </summary>
        private float GetPanelPixelsPerPoint()
        {
            // Try to get from panel (most accurate)
            if (root?.panel != null)
            {
                // scaledPixelsPerPoint accounts for both screen DPI and any panel scaling
                float panelScale = root.panel.scaledPixelsPerPoint;
                if (panelScale > 0f) return panelScale;
            }

            // Fallback: estimate from screen dimensions and reference resolution
            return Mathf.Max(1f, Screen.dpi / FALLBACK_DPI_REFERENCE);
        }

        private void OnWidthChanged(ChangeEvent<int> evt)
        {
            int val = Mathf.Clamp(evt.newValue, MazeSettings.MIN_SIZE, MazeSettings.MAX_SIZE);
            mazeController.SetWidth(val);

            if (sizeSlider != null && sizeSlider.value != val) sizeSlider.SetValueWithoutNotify(val);
        }

        private void OnHeightChanged(ChangeEvent<int> evt) => mazeController.SetHeight(Mathf.Clamp(evt.newValue, MazeSettings.MIN_SIZE, MazeSettings.MAX_SIZE));

        private void OnSizeSliderChanged(ChangeEvent<int> evt)
        {
            mazeController.SetWidth(evt.newValue);
            mazeController.SetHeight(evt.newValue);
            widthField?.SetValueWithoutNotify(evt.newValue);
            heightField?.SetValueWithoutNotify(evt.newValue);
        }

        private void OnSpeedChanged(ChangeEvent<int> evt)
        {
            vectorStepsPerSecond = Mathf.Max(1, evt.newValue);
            UpdateSpeedLabel();
        }

        private void UpdateSpeedLabel()
        {
            if (speedValueLabel == null) return;

            speedValueLabel.text = $"{Mathf.Max(1, vectorStepsPerSecond)} steps/s";
        }

        private void OnAlgorithmChanged(ChangeEvent<string> evt)
        {
            int index = algorithmOptions.IndexOf(evt.newValue);

            if (index >= 0 && index < algorithmTypeOptions.Count) mazeController.SetAlgorithmType(algorithmTypeOptions[index]);
        }

        private void OnTopologyChanged(ChangeEvent<string> evt)
        {
            if (topologyTypeMap.TryGetValue(evt.newValue, out var type)) mazeController.SetTopologyType(type);
            
        }

        private void OnVisualizerChanged(ChangeEvent<string> evt)
        {
            int index = visualizerOptions.IndexOf(evt.newValue);
            if (index >= 0)
            {
                visualizationManager.SetModeByIndex(index);
                if (mazeController.CurrentTopology != null) VisualizeCurrentMaze();
            }
        }

        private void OnColorModeChanged(ChangeEvent<string> evt)
        {
            var vectorVisualizer = mazeController.VisualizerRegistry != null ? mazeController.VisualizerRegistry.VectorVisualizer : null;
            if (vectorVisualizer != null && colorModeMap.TryGetValue(evt.newValue, out var mode))
                vectorVisualizer.ColorMode = mode;
        }

        private void OnMouseWheel(WheelEvent evt)
        {
            if (evt.ctrlKey)
            {
                zoomController.ApplyDelta(-evt.delta.y * MOUSE_WHEEL_ZOOM_SENSITIVITY);
                evt.StopPropagation();
            }
        }

        #endregion

        #region Visualization

        private void VisualizeCurrentMaze()
        {
            var topology = mazeController.CurrentTopology;
            if (topology == null) return;

            visualizationManager.Visualize(topology);
            FitToView();
        }

        #endregion

        #region Zoom

        private void FitToView()
        {
            if (mazeScrollView == null) return;

            Vector2 viewportSize = new(mazeScrollView.contentRect.width, mazeScrollView.contentRect.height);
            Vector2 contentSize = visualizationManager.GetContentSize();

            zoomController.FitToView(contentSize, viewportSize);
        }

        private void UpdateZoomLabel()
        {
            if (zoomLabel != null) zoomLabel.text = zoomController.ZoomPercentageText;
        }

        #endregion

        #region Maze Operations

        private void GenerateMaze()
        {
            if (mazeController == null) return;

            // If an animated generation is in progress, treat Generate as a request to skip.
            if (mazeController.IsGenerating)
            {
                UpdateStatus(Strings.SKIP_STATUS);
                mazeController.RequestSkipGeneration();
                return;
            }

            UpdateStatus(Strings.GENERATING_MAZE_STATUS);

            var vectorVisualizer = mazeController.VisualizerRegistry != null ? mazeController.VisualizerRegistry.VectorVisualizer : null;

            // Step-by-step animation is vector-only for now.
            if (visualizationManager.IsVectorMode)
            {
                skipButton?.SetEnabled(true);
                visualizationManager.ShowVectorView();

                int maxStepsPerFrame = Mathf.Max(1, vectorMaxStepsPerFrame);
                float stepsPerSecond = Mathf.Max(1f, vectorStepsPerSecond);

                bool fitted = false;
                lastVectorRenderTime = -999f;
                bool started = mazeController.StartGenerateMazeStepwiseSpeed(
                    stepsPerSecond: stepsPerSecond,
                    maxStepsPerFrame: maxStepsPerFrame,
                    onProgress: () =>
                    {
                        var topology = mazeController.CurrentTopology;
                        if (topology == null) return;

                        // Highlight the current cell being processed
                        var step = mazeController.LastStep;
                        if (step.To != null && vectorVisualizer != null)
                            vectorVisualizer.HighlightCell(step.To.Id);

                        float updatesPerSecond = Mathf.Max(1f, vectorRenderUpdatesPerSecond);
                        float minInterval = 1f / updatesPerSecond;

                        if (Time.unscaledTime - lastVectorRenderTime < minInterval) return;

                        lastVectorRenderTime = Time.unscaledTime;

                        if (vectorVisualizer != null) vectorVisualizer.Visualize(topology);
                        visualizationManager.ApplyZoom(zoomController.CurrentZoom);
                        visualizationManager.MarkDirtyRepaint();

                        if (!fitted)
                        {
                            fitted = true;
                            FitToView();
                        }
                    },
                    onComplete: () =>
                    {
                        skipButton?.SetEnabled(false);

                        // Clear highlights when generation completes
                        if (vectorVisualizer != null) vectorVisualizer.ClearHighlights();

                        // Final render + UI info
                        VisualizeCurrentMaze();

                        var settings = mazeController.Settings;
                        UpdateInfo($"{settings.Width} x {settings.Height} | {mazeController.CurrentTopologyType} | {mazeController.CurrentAlgorithmType}");
                        UpdateStatus(Strings.MAZE_GENERATED_STATUS);
                    }
                );

                if (!started)
                {
                    skipButton?.SetEnabled(false);
                    UpdateStatus(Strings.MAZE_FAILED_STATUS);
                }

                return;
            }

            // Non-vector modes generate instantly.
            if (!mazeController.GenerateMaze()) { UpdateStatus(Strings.MAZE_FAILED_STATUS); return; }

            VisualizeCurrentMaze();

            var currentSettings = mazeController.Settings;
            UpdateInfo($"{currentSettings.Width} x {currentSettings.Height} | {mazeController.CurrentTopologyType} | {mazeController.CurrentAlgorithmType}");
            UpdateStatus(Strings.MAZE_GENERATED_STATUS);
        }

        private void ClearMaze()
        {
            if (mazeController != null) mazeController.ClearMaze();
            visualizationManager?.ClearAll();

            zoomController.ResetZoom();
            UpdateZoomLabel();

            UpdateInfo(Strings.NO_MAZE_GENERATED_INFO);
            UpdateStatus(Strings.MAZE_CLEARED_STATUS);
        }

        #endregion

        #region UI Helpers

        private void UpdateStatus(string message) { if (statusLabel != null) statusLabel.text = message; }
        private void UpdateInfo(string message) { if (infoLabel != null) infoLabel.text = message; }

        #endregion
    }
}