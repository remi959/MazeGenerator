using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Assets.Scripts.Controllers;
using Assets.Scripts.Shared.Enums;
using Assets.Scripts.Visualization;
using Assets.Scripts.Shared.Helpers;

namespace Assets.Scripts.UI
{
    /// <summary>
    /// UI Controller for maze generation and visualization selection.
    /// </summary>
    public class UIController : MonoBehaviour
    {
        #region Serialized Fields

        [Header("References")]
        [SerializeField] private UIDocument uiDocument;
        [SerializeField] private MazeController mazeController;

        [Header("Settings")]
        [SerializeField] private bool generateOnStart = false;

        [Header("Zoom Settings")]
        [SerializeField] private float minZoom = 0.1f;
        [SerializeField] private float maxZoom = 10.0f;
        [SerializeField] private float zoomStep = 0.25f;

        #endregion

        #region Private Fields

        private VisualElement root;
        private IntegerField widthField;
        private IntegerField heightField;
        private SliderInt sizeSlider;
        private DropdownField algorithmDropdown;
        private DropdownField topologyDropdown;
        private DropdownField visualizerDropdown;
        private IntegerField seedField;
        private Button generateButton;
        private Button clearButton;
        private Label statusLabel;
        private Label infoLabel;
        private ScrollView mazeScrollView;
        private VisualElement mazeContainer;

        private VectorMazeVisualizer vectorVisualizer;
        private TextureMazeVisualizer textureVisualizer;
        private Mesh3DMazeVisualizer mesh3DVisualizer;
        private IsometricMazeVisualizer isometricVisualizer;

        private MazeVisualElement mazeVisualElement;
        private VisualElement textureElement;

        private Button zoomInButton;
        private Button zoomOutButton;
        private Button zoomResetButton;
        private Button zoomFitButton;
        private Label zoomLabel;
        private float currentZoom = 1.0f;

        private List<string> algorithmOptions;
        private List<AlgorithmType> algorithmTypeOptions;
        private List<string> topologyOptions;
        private List<string> visualizerOptions;

        private int currentVisualizerIndex = 0;

        #endregion

        #region Unity Lifecycle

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

        private void OnDisable()
        {
            UnregisterCallbacks();
        }

        #endregion

        #region Setup

        private void SetupUI()
        {
            InitializeVisualizers();
            QueryUIElements();
            SetupMazeDisplay();
            SetupDropdowns();
            RegisterCallbacks();
            SetDefaultValues();

            if (generateOnStart)
            {
                GenerateMaze();
            }
        }

        private void InitializeVisualizers()
        {
            // Get or create all visualizers
            vectorVisualizer = mazeController.GetComponent<VectorMazeVisualizer>();
            if (vectorVisualizer == null)
                vectorVisualizer = mazeController.gameObject.AddComponent<VectorMazeVisualizer>();

            textureVisualizer = mazeController.GetComponent<TextureMazeVisualizer>();
            if (textureVisualizer == null)
                textureVisualizer = mazeController.gameObject.AddComponent<TextureMazeVisualizer>();

            isometricVisualizer = mazeController.GetComponent<IsometricMazeVisualizer>();
            if (isometricVisualizer == null)
                isometricVisualizer = mazeController.gameObject.AddComponent<IsometricMazeVisualizer>();

            mesh3DVisualizer = mazeController.GetComponent<Mesh3DMazeVisualizer>();
            if (mesh3DVisualizer == null)
                mesh3DVisualizer = mazeController.gameObject.AddComponent<Mesh3DMazeVisualizer>();
        }

        private void QueryUIElements()
        {
            widthField = root.Q<IntegerField>(Strings.WIDTH_FIELD);
            heightField = root.Q<IntegerField>(Strings.HEIGHT_FIELD);
            sizeSlider = root.Q<SliderInt>(Strings.SIZE_SLIDER);
            algorithmDropdown = root.Q<DropdownField>(Strings.ALGORITHM_DROPDOWN);
            topologyDropdown = root.Q<DropdownField>(Strings.TOPOLOGY_DROPDOWN);
            visualizerDropdown = root.Q<DropdownField>(Strings.VISUALIZER_DROPDOWN);
            seedField = root.Q<IntegerField>(Strings.SEED_FIELD);
            generateButton = root.Q<Button>(Strings.GENERATE_BUTTON);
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
        }

        private void SetupMazeDisplay()
        {
            if (mazeContainer == null) return;

            mazeVisualElement = new()
            {
                name = "maze-visual",
                Visualizer = vectorVisualizer
            };
            mazeVisualElement.style.minWidth = 100;
            mazeVisualElement.style.minHeight = 100;

            textureElement = new();
            {
                name = "maze-texture";
            };
            textureElement.style.flexGrow = 0;
            textureElement.style.flexShrink = 0;

            mazeContainer.Clear();
            mazeContainer.Add(mazeVisualElement);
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

            topologyOptions = new List<string> { "Rectangular", "Hexagonal", "Triangular" };
            if (topologyDropdown != null)
            {
                topologyDropdown.choices = topologyOptions;
                topologyDropdown.index = 0;
            }

            visualizerOptions = new List<string> { "Vector (Smooth)", "Texture (Pixel)", "Isometric (3D)", "3D Mesh" };
            if (visualizerDropdown != null)
            {
                visualizerDropdown.choices = visualizerOptions;
                visualizerDropdown.index = 0;
            }
        }

        private void RegisterCallbacks()
        {
            generateButton?.RegisterCallback<ClickEvent>(OnGenerateClicked);
            clearButton?.RegisterCallback<ClickEvent>(OnClearClicked);
            widthField?.RegisterValueChangedCallback(OnWidthChanged);
            heightField?.RegisterValueChangedCallback(OnHeightChanged);
            seedField?.RegisterValueChangedCallback(OnSeedChanged);
            sizeSlider?.RegisterValueChangedCallback(OnSizeSliderChanged);
            algorithmDropdown?.RegisterValueChangedCallback(OnAlgorithmChanged);
            topologyDropdown?.RegisterValueChangedCallback(OnTopologyChanged);
            visualizerDropdown?.RegisterValueChangedCallback(OnVisualizerChanged);

            zoomInButton?.RegisterCallback<ClickEvent>(OnZoomInClicked);
            zoomOutButton?.RegisterCallback<ClickEvent>(OnZoomOutClicked);
            zoomResetButton?.RegisterCallback<ClickEvent>(OnZoomResetClicked);
            zoomFitButton?.RegisterCallback<ClickEvent>(OnZoomFitClicked);

            mazeScrollView?.RegisterCallback<WheelEvent>(OnMouseWheel);
        }

        private void UnregisterCallbacks()
        {
            generateButton?.UnregisterCallback<ClickEvent>(OnGenerateClicked);
            clearButton?.UnregisterCallback<ClickEvent>(OnClearClicked);
            widthField?.UnregisterValueChangedCallback(OnWidthChanged);
            heightField?.UnregisterValueChangedCallback(OnHeightChanged);
            seedField?.UnregisterValueChangedCallback(OnSeedChanged);
            sizeSlider?.UnregisterValueChangedCallback(OnSizeSliderChanged);
            algorithmDropdown?.UnregisterValueChangedCallback(OnAlgorithmChanged);
            topologyDropdown?.UnregisterValueChangedCallback(OnTopologyChanged);
            visualizerDropdown?.UnregisterValueChangedCallback(OnVisualizerChanged);

            zoomInButton?.UnregisterCallback<ClickEvent>(OnZoomInClicked);
            zoomOutButton?.UnregisterCallback<ClickEvent>(OnZoomOutClicked);
            zoomResetButton?.UnregisterCallback<ClickEvent>(OnZoomResetClicked);
            zoomFitButton?.UnregisterCallback<ClickEvent>(OnZoomFitClicked);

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

            UpdateZoomLabel();
            UpdateStatus(Strings.READY_STATUS);
        }

        #endregion

        #region Event Handlers

        private void OnGenerateClicked(ClickEvent evt) => GenerateMaze();

        private void OnClearClicked(ClickEvent evt) => ClearMaze();

        private void OnSeedChanged(ChangeEvent<int> evt)
        {
            if (mazeController == null) return;
            mazeController.SetSeed(evt.newValue);
        }

        private void OnZoomInClicked(ClickEvent evt) => SetZoom(currentZoom + zoomStep);

        private void OnZoomOutClicked(ClickEvent evt) => SetZoom(currentZoom - zoomStep);

        private void OnZoomResetClicked(ClickEvent evt) => SetZoom(1.0f);

        private void OnZoomFitClicked(ClickEvent evt) => FitToView();

        private void OnWidthChanged(ChangeEvent<int> evt)
        {
            int val = Mathf.Clamp(evt.newValue, 10, 250);
            mazeController.SetWidth(val);
            if (sizeSlider != null && sizeSlider.value != val)
                sizeSlider.SetValueWithoutNotify(val);
        }

        private void OnHeightChanged(ChangeEvent<int> evt)
        {
            mazeController.SetHeight(Mathf.Clamp(evt.newValue, 10, 250));
        }

        private void OnSizeSliderChanged(ChangeEvent<int> evt)
        {
            mazeController.SetWidth(evt.newValue);
            mazeController.SetHeight(evt.newValue);
            widthField?.SetValueWithoutNotify(evt.newValue);
            heightField?.SetValueWithoutNotify(evt.newValue);
        }

        private void OnAlgorithmChanged(ChangeEvent<string> evt)
        {
            int index = algorithmOptions.IndexOf(evt.newValue);
            if (index >= 0 && index < algorithmTypeOptions.Count)
                mazeController.SetAlgorithmType(algorithmTypeOptions[index]);
        }

        private void OnTopologyChanged(ChangeEvent<string> evt)
        {
            int index = topologyOptions.IndexOf(evt.newValue);
            if (index >= 0)
            {
                TopologyType type = index switch
                {
                    0 => TopologyType.Rectangular,
                    1 => TopologyType.Hexagonal,
                    2 => TopologyType.Triangular,
                    _ => TopologyType.Rectangular
                };
                mazeController.SetTopologyType(type);
            }
        }

        private void OnVisualizerChanged(ChangeEvent<string> evt)
        {
            int index = visualizerOptions.IndexOf(evt.newValue);
            if (index >= 0)
            {
                currentVisualizerIndex = index;
                if (mazeController.CurrentTopology != null)
                {
                    VisualizeCurrentMaze();
                }
            }
        }

        private void OnMouseWheel(WheelEvent evt)
        {
            if (evt.ctrlKey)
            {
                SetZoom(currentZoom - evt.delta.y * 0.1f);
                evt.StopPropagation();
            }
        }

        #endregion

        #region Visualization

        private void VisualizeCurrentMaze()
        {
            var topology = mazeController.CurrentTopology;
            if (topology == null) return;

            switch (currentVisualizerIndex)
            {
                case 0: // Vector
                    vectorVisualizer.Visualize(topology);
                    ShowVectorView();
                    break;
                case 1: // Texture
                    textureVisualizer.Visualize(topology);
                    ShowTextureView(textureVisualizer.MazeTexture);
                    break;
                case 2: // Isometric
                    isometricVisualizer.Visualize(topology);
                    ShowTextureView(isometricVisualizer.Texture);
                    break;
                case 3: // 3D Mesh
                    mesh3DVisualizer.Visualize(topology);
                    ShowTextureView(mesh3DVisualizer.Texture);
                    break;
            }

            FitToView();
        }

        private void ShowVectorView()
        {
            mazeContainer.Clear();
            mazeContainer.Add(mazeVisualElement);
            mazeVisualElement.MarkDirtyRepaint();
            ApplyZoom();
        }

        private void ShowTextureView(Texture2D texture)
        {
            if (texture == null)
            {
                Debug.LogWarning("[UIController] Texture is null!");
                return;
            }

            mazeContainer.Clear();
            mazeContainer.Add(textureElement);

            textureElement.style.backgroundImage = new StyleBackground(texture);
            float width = texture.width * currentZoom;
            float height = texture.height * currentZoom;
            textureElement.style.width = width;
            textureElement.style.height = height;
            textureElement.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));

            Debug.Log($"[UIController] Showing {texture.width}x{texture.height} texture");
        }

        #endregion

        #region Zoom

        private void SetZoom(float zoom)
        {
            currentZoom = Mathf.Clamp(zoom, minZoom, maxZoom);
            ApplyZoom();
            UpdateZoomLabel();
        }

        private void ApplyZoom()
        {
            if (currentVisualizerIndex == 0) // Vector
            {
                if (mazeVisualElement != null)
                {
                    mazeVisualElement.Zoom = currentZoom;
                    mazeVisualElement.MarkDirtyRepaint();
                }
            }
            else // Texture-based
            {
                Texture2D texture = currentVisualizerIndex switch
                {
                    1 => textureVisualizer?.MazeTexture,
                    2 => isometricVisualizer?.Texture,
                    3 => mesh3DVisualizer?.Texture,
                    _ => null
                };

                if (texture != null && textureElement != null)
                {
                    textureElement.style.width = texture.width * currentZoom;
                    textureElement.style.height = texture.height * currentZoom;
                }
            }
        }

        private void FitToView()
        {
            if (mazeScrollView == null) return;

            float availableWidth = mazeScrollView.contentRect.width - 40;
            float availableHeight = mazeScrollView.contentRect.height - 40;
            if (availableWidth <= 0 || availableHeight <= 0) return;

            float mazeWidth = 0, mazeHeight = 0;

            if (currentVisualizerIndex == 0 && vectorVisualizer != null)
            {
                var size = vectorVisualizer.MazeSize;
                mazeWidth = size.x;
                mazeHeight = size.y;
            }
            else
            {
                Texture2D texture = currentVisualizerIndex switch
                {
                    1 => textureVisualizer?.MazeTexture,
                    2 => isometricVisualizer?.Texture,
                    3 => mesh3DVisualizer?.Texture,
                    _ => null
                };

                if (texture != null)
                {
                    mazeWidth = texture.width;
                    mazeHeight = texture.height;
                }
            }

            if (mazeWidth <= 0 || mazeHeight <= 0) return;

            float fitZoom = Mathf.Min(availableWidth / mazeWidth, availableHeight / mazeHeight);
            SetZoom(fitZoom);
        }

        private void UpdateZoomLabel()
        {
            if (zoomLabel != null)
                zoomLabel.text = $"{Mathf.RoundToInt(currentZoom * 100)}%";
        }

        #endregion

        #region Maze Operations

        private void GenerateMaze()
        {
            if (mazeController == null) return;

            UpdateStatus(Strings.GENERATING_MAZE_STATUS);

            if (!mazeController.GenerateMaze())
            {
                UpdateStatus("Generation failed!");
                return;
            }

            VisualizeCurrentMaze();

            var settings = mazeController.Settings;
            UpdateInfo($"{settings.Width} x {settings.Height} | {mazeController.CurrentTopologyType} | {mazeController.CurrentAlgorithmType}");
            UpdateStatus(Strings.MAZE_GENERATED_STATUS);
        }

        private void ClearMaze()
        {
            mazeController?.ClearMaze();
            vectorVisualizer?.Clear();
            textureVisualizer?.Clear();
            isometricVisualizer?.Clear();
            mesh3DVisualizer?.Clear();

            currentZoom = 1.0f;
            UpdateZoomLabel();
            mazeVisualElement?.MarkDirtyRepaint();

            UpdateInfo(Strings.NO_MAZE_GENERATED_INFO);
            UpdateStatus(Strings.MAZE_CLEARED_STATUS);
        }

        #endregion

        #region UI Helpers

        private void UpdateStatus(string message)
        {
            if (statusLabel != null) statusLabel.text = message;
        }

        private void UpdateInfo(string message)
        {
            if (infoLabel != null) infoLabel.text = message;
        }

        #endregion
    }
}