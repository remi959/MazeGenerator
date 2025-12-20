using System.Collections.Generic;
using System.Linq;
using Assets.Scripts.Data;
using Assets.Scripts.Shared.Enums;
using Assets.Scripts.Shared.Interfaces;

namespace Assets.Scripts.Core
{

    /// <summary>
    /// Abstract base class for maze generation algorithms.
    /// Works with any IMazeTopology implementation.
    /// </summary>
    public abstract class AlgorithmBase
    {
        #region Properties

        public abstract AlgorithmType Type { get; }
        public abstract string DisplayName { get; }

        protected System.Random Random { get; private set; }

        #endregion

        #region Public Methods

        /// <summary>
        /// Generates a maze using the provided topology.
        /// </summary>
        /// <param name="topology">The maze topology to generate on.</param>
        /// <param name="settings">Generation settings.</param>
        public void Generate(IMazeTopology topology, MazeSettings settings)
        {
            // Initialize random
            int seed = settings.UseRandomSeed
                ? System.Environment.TickCount
                : settings.Seed;
            Random = new System.Random(seed);

            // Reset topology state
            topology.Reset();

            // Execute algorithm
            ExecuteAlgorithm(topology);
        }

        #endregion

        #region Protected Methods

        /// <summary>
        /// Implements the specific generation algorithm.
        /// </summary>
        /// <param name="topology">The topology to generate on.</param>
        protected abstract void ExecuteAlgorithm(IMazeTopology topology);

        /// <summary>
        /// Gets a random element from a collection.
        /// </summary>
        protected T GetRandomElement<T>(IList<T> list)
        {
            if (list == null || list.Count == 0) return default;
            return list[Random.Next(list.Count)];
        }

        protected T GetRandomElement<T>(IEnumerable<T> enumerable)
        {
            var list = enumerable.ToList();
            return GetRandomElement(list);
        }

        #endregion
    }
}