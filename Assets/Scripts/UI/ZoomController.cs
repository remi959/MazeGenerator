using System;
using UnityEngine;

namespace Assets.Scripts.UI
{
    /// <summary>
    /// Manages zoom state and calculations for maze visualization.
    /// </summary>
    [Serializable]
    public class ZoomController
    {
        #region Constants

        private const float DEFAULT_VIEWPORT_PADDING = 40f;

        #endregion

        #region Fields

        [SerializeField] private float minZoom = 0.1f;
        [SerializeField] private float maxZoom = 10.0f;
        [SerializeField] private float zoomStep = 0.25f;

        private float currentZoom = 1.0f;

        #endregion

        #region Events

        /// <summary>
        /// Fired when zoom level changes. Passes the new zoom value.
        /// </summary>
        public event Action<float> OnZoomChanged;

        #endregion

        #region Properties

        /// <summary>
        /// Current zoom level (1.0 = 100%).
        /// </summary>
        public float CurrentZoom => currentZoom;

        /// <summary>
        /// Minimum allowed zoom level.
        /// </summary>
        public float MinZoom => minZoom;

        /// <summary>
        /// Maximum allowed zoom level.
        /// </summary>
        public float MaxZoom => maxZoom;

        /// <summary>
        /// Step size for zoom in/out operations.
        /// </summary>
        public float ZoomStep => zoomStep;

        /// <summary>
        /// Current zoom as percentage string (e.g., "150%").
        /// </summary>
        public string ZoomPercentageText => $"{Mathf.RoundToInt(currentZoom * 100)}%";

        #endregion

        #region Public Methods

        /// <summary>
        /// Sets the zoom level, clamping to valid range.
        /// </summary>
        /// <param name="zoom">Desired zoom level.</param>
        /// <returns>The actual zoom level after clamping.</returns>
        public float SetZoom(float zoom)
        {
            float newZoom = Mathf.Clamp(zoom, minZoom, maxZoom);
            
            if (!Mathf.Approximately(currentZoom, newZoom))
            {
                currentZoom = newZoom;
                OnZoomChanged?.Invoke(currentZoom);
            }
            
            return currentZoom;
        }

        /// <summary>
        /// Increases zoom by the configured step amount.
        /// </summary>
        /// <returns>The new zoom level.</returns>
        public float ZoomIn() => SetZoom(currentZoom + zoomStep);

        /// <summary>
        /// Decreases zoom by the configured step amount.
        /// </summary>
        /// <returns>The new zoom level.</returns>
        public float ZoomOut() => SetZoom(currentZoom - zoomStep);

        /// <summary>
        /// Resets zoom to 100%.
        /// </summary>
        /// <returns>The new zoom level (1.0).</returns>
        public float ResetZoom() => SetZoom(1.0f);

        /// <summary>
        /// Calculates zoom level to fit content within viewport.
        /// </summary>
        /// <param name="contentSize">Size of the content to fit.</param>
        /// <param name="viewportSize">Size of the available viewport.</param>
        /// <param name="padding">Padding around content (default 40px).</param>
        /// <returns>The calculated fit zoom level.</returns>
        public float CalculateFitZoom(Vector2 contentSize, Vector2 viewportSize, float padding = DEFAULT_VIEWPORT_PADDING)
        {
            float availableWidth = viewportSize.x - padding;
            float availableHeight = viewportSize.y - padding;

            if (availableWidth <= 0 || availableHeight <= 0) return currentZoom;
            if (contentSize.x <= 0 || contentSize.y <= 0) return currentZoom;

            return Mathf.Min(availableWidth / contentSize.x, availableHeight / contentSize.y);
        }

        /// <summary>
        /// Calculates and applies zoom to fit content within viewport.
        /// </summary>
        /// <param name="contentSize">Size of the content to fit.</param>
        /// <param name="viewportSize">Size of the available viewport.</param>
        /// <param name="padding">Padding around content.</param>
        /// <returns>The applied zoom level.</returns>
        public float FitToView(Vector2 contentSize, Vector2 viewportSize, float padding = DEFAULT_VIEWPORT_PADDING)
        {
            float fitZoom = CalculateFitZoom(contentSize, viewportSize, padding);
            return SetZoom(fitZoom);
        }

        /// <summary>
        /// Applies a delta zoom change.
        /// </summary>
        /// <param name="delta">Amount to change zoom by.</param>
        /// <returns>The new zoom level.</returns>
        public float ApplyDelta(float delta) => SetZoom(currentZoom + delta);

        #endregion
    }
}