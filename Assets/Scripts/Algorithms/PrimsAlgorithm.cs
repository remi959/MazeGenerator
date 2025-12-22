using System.Collections.Generic;
using Assets.Scripts.Core;
using Assets.Scripts.Shared.Enums;
using Assets.Scripts.Shared.Interfaces;

namespace Assets.Scripts.Algorithms
{
    /// <summary>
    /// Randomized Prim's algorithm
    /// Steps:
    /// 1) Pick a random starting cell and mark it visited.
    /// 2) Add all unvisited neighbors of the visited region to a "frontier" list.
    /// 3) While the frontier is not empty:
    ///    a. Pick a random frontier cell.
    ///    b. Connect it (carve a passage) to one of its already-visited neighbors.
    ///    c. Mark the frontier cell visited and add its unvisited neighbors to the frontier.
    /// </summary>
    public class PrimsAlgorithm : AlgorithmBase
    {
        // Pooled list to avoid allocations during generation
        private readonly List<CellBase> tempVisitedNeighbors = new(8);

        public override AlgorithmType Type => AlgorithmType.Prims;
        public override string DisplayName => "Prim's Algorithm";

        protected override void ExecuteAlgorithm(IMazeTopology topology)
        {
            foreach (var step in ExecuteAlgorithmSteps(topology)) { }
        }

        protected override IEnumerable<MazeStep> ExecuteAlgorithmSteps(IMazeTopology topology)
        {
            CellBase start = topology.GetRandomCell(Random);
            if (start == null) yield break;

            start.Visited = true;

            var frontier = new List<CellBase>();
            var inFrontier = new HashSet<int>();

            void AddFrontierFrom(CellBase cell)
            {
                foreach (var n in cell.GetUnvisitedNeighbors())
                {
                    if (n == null) continue;
                    if (inFrontier.Add(n.Id)) frontier.Add(n);
                }
            }

            AddFrontierFrom(start);

            while (frontier.Count > 0)
            {
                CellBase cell = GetRandomElement(frontier);
                frontier.Remove(cell);
                inFrontier.Remove(cell.Id);

                tempVisitedNeighbors.Clear();

                foreach (var n in cell.Neighbors)
                    if (n != null && n.Visited)
                        tempVisitedNeighbors.Add(n);

                CellBase neighbor = GetRandomElement(tempVisitedNeighbors);
                if (neighbor == null) continue;

                cell.Link(neighbor);
                cell.Visited = true;
                AddFrontierFrom(cell);

                yield return new MazeStep(neighbor, cell);
            }
        }
    }
}
