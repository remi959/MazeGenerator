namespace Assets.Scripts.Shared.Helpers
{
    /// <summary>
    /// Centralized string constants for UI elements and event names.
    /// </summary>
    public static class Strings
    {
        /// ---------------------------------------------------------------------
        /// UI Element Identifiers
        /// ---------------------------------------------------------------------   
        public const string WIDTH_FIELD = "width-field";
        public const string HEIGHT_FIELD = "height-field";
        public const string SIZE_SLIDER = "size-slider";
        public const string SPEED_SLIDER = "speed-slider";
        public const string SPEED_VALUE_LABEL = "speed-value-label";
        public const string ALGORITHM_DROPDOWN = "algorithm-dropdown";
        public const string TOPOLOGY_DROPDOWN = "topology-dropdown";
        public const string VISUALIZER_DROPDOWN = "visualizer-dropdown";
        public const string SEED_FIELD = "seed-field";
        public const string GENERATE_BUTTON = "generate-button";
        public const string SKIP_BUTTON = "skip-button";
        public const string CLEAR_BUTTON = "clear-button";
        public const string STATUS_LABEL = "status-label";
        public const string INFO_LABEL = "info-label";
        public const string MAZE_IMAGE = "maze-image";
        public const string MAZE_CONTAINER = "maze-container";
        public const string MAZE_SCROLL_VIEW = "maze-scroll-view";
        public const string ZOOM_IN_BUTTON = "zoom-in-button";
        public const string ZOOM_OUT_BUTTON = "zoom-out-button";
        public const string ZOOM_RESET_BUTTON = "zoom-reset-button";
        public const string ZOOM_FIT_BUTTON = "zoom-fit-button";
        public const string ZOOM_LABEL = "zoom-label";
        public const string SETTINGS_TOGGLE_BUTTON = "settings-toggle-button";
        public const string SETTINGS_PANEL = "settings-panel";
        public const string SETTINGS_HIDDEN_CLASS = "settings-hidden";
        public const string COLOR_MODE_DROPDOWN = "color-mode-dropdown";

        /// ---------------------------------------------------------------------
        /// Event Names
        /// ---------------------------------------------------------------------
        public const string READY_STATUS = "Ready";
        public const string NO_CONTROLLER_STATUS = "Error: No controller!";
        public const string MAZE_GENERATED_STATUS = "Maze Generated";
        public const string MAZE_CLEARED_STATUS = "Maze Cleared";
        public const string MAZE_FAILED_STATUS = "Maze Generation Failed";
        public const string GENERATING_MAZE_STATUS = "Generating maze...";
        public const string SKIP_STATUS = "Skipping...";

        /// ---------------------------------------------------------------------
        /// Event Info
        /// ---------------------------------------------------------------------
        public const string NO_MAZE_GENERATED_INFO = "No maze generated";

        /// ---------------------------------------------------------------------
        /// Algorithm Names
        /// ---------------------------------------------------------------------
        public const string RECURSIVE_BACKTRACKER_NAME = "Recursive Backtracker";

        /// ---------------------------------------------------------------------
        /// Visualizer Names
        /// ---------------------------------------------------------------------
        public const string VECTOR_VISUALIZER_NAME = "Vector (2D)";
        public const string TEXTURE_VISUALIZER_NAME = "Texture (2D)";
        public const string ISOMETRIC_VISUALIZER_NAME = "Isometric (2.5D)";
    }
}