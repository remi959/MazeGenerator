using System.Collections.Generic;
using Assets.Scripts.Core;
using Assets.Scripts.Shared.Enums;
using Assets.Scripts.Shared.Helpers;
using Assets.Scripts.Shared.Interfaces;

namespace Assets.Scripts.Algorithms
{
    /// <summary>
    /// Implements the Recursive Backtracker maze generation algorithm.
    /// Steps:
    /// 1. Starts at a random cell
    /// 2. Marks current cell as visited
    /// 3. While there are unvisited neighbors:
    ///    - Choose random unvisited neighbor
    ///    - Remove wall between current and chosen
    ///    - Recursively visit chosen cell
    /// 4. Backtrack when no unvisited neighbors remain
    /// </summary>
    public class RecursiveBacktracker : AlgorithmBase
    {
        // Pooled list to avoid LINQ allocations in hot paths
        private readonly List<CellBase> tempUnvisitedNeighbors = new(8);

        public override AlgorithmType Type => AlgorithmType.RecursiveBacktracker;
        public override string DisplayName => Strings.RECURSIVE_BACKTRACKER_NAME;

        protected override void ExecuteAlgorithm(IMazeTopology topology)
        {
            foreach (var step in ExecuteAlgorithmSteps(topology)) { }
        }

        protected override IEnumerable<MazeStep> ExecuteAlgorithmSteps(IMazeTopology topology)
        {
            var stack = new Stack<CellBase>();

            CellBase currentCell = topology.GetRandomCell(Random);
            if (currentCell == null) yield break;

            currentCell.Visited = true;
            stack.Push(currentCell);

            while (stack.Count > 0)
            {
                currentCell = stack.Peek();

                // Use pooled list to avoid LINQ allocation
                tempUnvisitedNeighbors.Clear();
                foreach (var n in currentCell.GetUnvisitedNeighbors())
                    tempUnvisitedNeighbors.Add(n);

                if (tempUnvisitedNeighbors.Count > 0)
                {
                    CellBase chosen = GetRandomElement(tempUnvisitedNeighbors);
                    currentCell.Link(chosen);
                    chosen.Visited = true;
                    stack.Push(chosen);

                    yield return new MazeStep(currentCell, chosen);
                }
                else stack.Pop();
            }
        }
    }
}