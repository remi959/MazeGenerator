using Assets.Scripts.Shared.Enums;
using Assets.Scripts.Shared.Helpers;
using UnityEngine;

namespace Assets.Scripts.Visualization
{
    /// <summary>
    /// Calculates highlight colors for maze generation visualization.
    /// 
    /// Color modes:
    /// - Solid: Single color with fading trail
    /// - Rainbow: Full spectrum cycling based on visit order
    /// - Heat: Blue (cold/old) to red (hot/new) gradient
    /// - Ocean: Deep blue to seafoam green gradient
    /// - Neon: Purple to magenta gradient
    /// - Grayscale: Dark to light gray gradient
    /// </summary>
    public static class HighlightColorCalculator
    {
        #region Public Methods

        /// <summary>
        /// Gets the color for a cell based on its intensity and the specified color mode.
        /// </summary>
        /// <param name="mode">The color mode to use.</param>
        /// <param name="intensity">Value from 0 to 1 indicating cell age in trail (1 = newest).</param>
        /// <param name="trailColor">Base trail color (used for Solid mode).</param>
        /// <param name="highlightColor">Highlight color for newest cell (used for Solid mode).</param>
        /// <returns>The computed color for this cell.</returns>
        public static Color GetColor(HighlightColorMode mode, float intensity, Color trailColor, Color highlightColor)
        {
            return mode switch
            {
                HighlightColorMode.Solid => GetSolidColor(intensity, trailColor, highlightColor),
                HighlightColorMode.Rainbow => GetRainbowColor(intensity),
                HighlightColorMode.Heat => GetHeatColor(intensity),
                HighlightColorMode.Ocean => GetOceanColor(intensity),
                HighlightColorMode.Neon => GetNeonColor(intensity),
                HighlightColorMode.Grayscale => GetGrayscaleColor(intensity),
                _ => GetSolidColor(intensity, trailColor, highlightColor)
            };
        }

        #endregion

        #region Color Mode Implementations

        /// <summary>
        /// Solid: Lerp between trail and highlight color.
        /// </summary>
        private static Color GetSolidColor(float intensity, Color trailColor, Color highlightColor)
        {
            return Color.Lerp(trailColor, highlightColor, intensity);
        }

        /// <summary>
        /// Rainbow: cycles through the full hue spectrum.
        /// </summary>
        private static Color GetRainbowColor(float intensity)
        {
            float hue = intensity * Colors.RainbowHueRange;
            return Color.HSVToRGB(hue, Colors.RainbowSaturation, Colors.RainbowValue);
        }

        /// <summary>
        /// Heat: blue (cold) to red (hot) gradient.
        /// </summary>
        private static Color GetHeatColor(float intensity)
        {
            if (intensity < 0.25f)
            {
                float t = intensity / 0.25f;
                return Color.Lerp(Colors.HeatBlue, Colors.HeatCyan, t);
            }
            else if (intensity < 0.5f)
            {
                float t = (intensity - 0.25f) / 0.25f;
                return Color.Lerp(Colors.HeatCyan, Colors.HeatGreen, t);
            }
            else if (intensity < 0.75f)
            {
                float t = (intensity - 0.5f) / 0.25f;
                return Color.Lerp(Colors.HeatGreen, Colors.HeatYellow, t);
            }
            else
            {
                float t = (intensity - 0.75f) / 0.25f;
                return Color.Lerp(Colors.HeatYellow, Colors.HeatRed, t);
            }
        }

        /// <summary>
        /// Ocean: deep blue to seafoam green gradient.
        /// </summary>
        private static Color GetOceanColor(float intensity)
        {
            if (intensity < 0.5f)
                return Color.Lerp(Colors.OceanDeepBlue, Colors.OceanMidBlue, intensity * 2f);
            else
                return Color.Lerp(Colors.OceanMidBlue, Colors.OceanSeafoam, (intensity - 0.5f) * 2f);
        }

        /// <summary>
        /// Neon: purple to magenta/pink gradient.
        /// </summary>
        private static Color GetNeonColor(float intensity)
        {
            if (intensity < 0.5f)
                return Color.Lerp(Colors.NeonDeepPurple, Colors.NeonViolet, intensity * 2f);
            else
                return Color.Lerp(Colors.NeonViolet, Colors.NeonMagenta, (intensity - 0.5f) * 2f);
        }

        /// <summary>
        /// Grayscale: dark gray to white gradient.
        /// </summary>
        private static Color GetGrayscaleColor(float intensity)
        {
            float value = Mathf.Lerp(Colors.GrayscaleMin, Colors.GrayscaleMax, intensity);
            return new Color(value, value, value);
        }

        #endregion
    }
}
