using UnityEngine;

namespace Assets.Scripts.Shared.Helpers
{
    /// <summary>
    /// Centralized math constants for geometry calculations.
    /// </summary>
    public static class MathConstants
    {
        #region Trigonometry

        /// <summary>
        /// Square root of 3, used in hexagonal and triangular geometry.
        /// </summary>
        public static readonly float Sqrt3 = Mathf.Sqrt(3f);

        /// <summary>
        /// Half of sqrt(3), commonly used for triangle height calculations.
        /// </summary>
        public static readonly float HalfSqrt3 = Sqrt3 / 2f;

        /// <summary>
        /// Cosine of 30 degrees (sqrt(3)/2), used in isometric projection.
        /// </summary>
        public const float Cos30 = 0.8660254f;

        /// <summary>
        /// Sine of 30 degrees (0.5), used in isometric projection.
        /// </summary>
        public const float Sin30 = 0.5f;

        #endregion

        #region Hex Geometry

        /// <summary>
        /// Vertical spacing multiplier for pointy-top hexagons (1.5 * size).
        /// </summary>
        public const float HexVerticalSpacing = 1.5f;

        /// <summary>
        /// Horizontal offset for odd rows in pointy-top hex grids.
        /// </summary>
        public const float HexOddRowOffset = 0.5f;

        #endregion
    }
}
