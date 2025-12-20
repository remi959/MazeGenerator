using UnityEngine;

namespace Assets.Scripts.Data
{
    /// <summary>
    /// Configuration settings for maze generation.
    /// Contains all parameters needed to generate a maze.
    /// </summary>
    [System.Serializable]
    public class MazeSettings
    {
        #region Constants

        public const int MIN_SIZE = 10;
        public const int MAX_SIZE = 250;
        public const int DEFAULT_SIZE = 20;

        #endregion

        #region Fields

        [SerializeField] private int width = DEFAULT_SIZE;
        [SerializeField] private int height = DEFAULT_SIZE;
        [SerializeField] private int seed = -1; // -1 = random seed

        #endregion

        #region Properties

        /// <summary>
        /// Width of the maze in cells.
        /// Clamped between MIN_SIZE and MAX_SIZE.
        /// </summary>
        public int Width
        {
            get => width;
            set => width = Mathf.Clamp(value, MIN_SIZE, MAX_SIZE);
        }

        /// <summary>
        /// Height of the maze in cells.
        /// Clamped between MIN_SIZE and MAX_SIZE.
        /// </summary>
        public int Height
        {
            get => height;
            set => height = Mathf.Clamp(value, MIN_SIZE, MAX_SIZE);
        }

        /// <summary>
        /// Random seed for reproducible maze generation.
        /// Set to -1 for random seed each generation.
        /// </summary>
        public int Seed
        {
            get => seed;
            set => seed = value;
        }

        /// <summary>
        /// Whether to use a random seed.
        /// </summary>
        public bool UseRandomSeed => seed < 0;

        #endregion

        #region Constructor

        /// <summary>
        /// Creates default maze settings.
        /// </summary>
        public MazeSettings() { }

        /// <summary>
        /// Creates maze settings with specified dimensions.
        /// </summary>
        /// <param name="width">Maze width in cells.</param>
        /// <param name="height">Maze height in cells.</param>
        public MazeSettings(int width, int height)
        {
            Width = width;
            Height = height;
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Validates that current settings are within acceptable bounds.
        /// </summary>
        /// <returns>True if settings are valid.</returns>
        public bool IsValid()
        {
            return Width >= MIN_SIZE && Width <= MAX_SIZE && Height >= MIN_SIZE && Height <= MAX_SIZE;
        }

        #endregion
    }
}