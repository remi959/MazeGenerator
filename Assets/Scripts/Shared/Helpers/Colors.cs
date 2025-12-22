using UnityEngine;

namespace Assets.Scripts.Shared.Helpers
{
    /// <summary>
    /// Centralized color constants for visualization.
    /// </summary>
    public static class Colors
    {
        #region Heat Gradient Colors

        public static readonly Color HeatBlue = new(0.1f, 0.1f, 0.8f);
        public static readonly Color HeatCyan = new(0.1f, 0.8f, 0.9f);
        public static readonly Color HeatGreen = new(0.2f, 0.9f, 0.2f);
        public static readonly Color HeatYellow = new(1f, 0.95f, 0.2f);
        public static readonly Color HeatRed = new(1f, 0.2f, 0.1f);

        #endregion

        #region Ocean Gradient Colors

        public static readonly Color OceanDeepBlue = new(0.05f, 0.15f, 0.4f);
        public static readonly Color OceanMidBlue = new(0.1f, 0.4f, 0.7f);
        public static readonly Color OceanSeafoam = new(0.4f, 0.9f, 0.8f);

        #endregion

        #region Neon Gradient Colors

        public static readonly Color NeonDeepPurple = new(0.3f, 0.1f, 0.5f);
        public static readonly Color NeonViolet = new(0.6f, 0.2f, 0.8f);
        public static readonly Color NeonMagenta = new(1f, 0.2f, 0.8f);

        #endregion

        #region Grayscale Constants

        public const float GrayscaleMin = 0.3f;
        public const float GrayscaleMax = 0.95f;

        #endregion

        #region Rainbow Constants

        /// <summary>
        /// Maximum hue value for rainbow gradient (stops before full loop to avoid red-to-red).
        /// </summary>
        public const float RainbowHueRange = 0.85f;
        public const float RainbowSaturation = 0.9f;
        public const float RainbowValue = 0.95f;

        #endregion

        #region Isometric Visualizer Defaults

        public static readonly Color IsometricLeftWall = new(0.7f, 0.7f, 0.7f);
        public static readonly Color IsometricRightWall = new(0.5f, 0.5f, 0.5f);
        public static readonly Color IsometricFloor = new(0.3f, 0.3f, 0.3f);
        public static readonly Color IsometricOutline = new(0.1f, 0.1f, 0.1f);

        #endregion

        #region Vector Visualizer Defaults

        public static readonly Color VectorHighlight = new(0.2f, 0.8f, 0.2f, 1f);
        public static readonly Color VectorTrail = new(0.6f, 0.9f, 0.6f, 1f);

        #endregion

        #region Placeholder Colors

        public const float PlaceholderBackground = 0.2f;
        public const float PlaceholderCross = 0.4f;

        #endregion
    }
}
