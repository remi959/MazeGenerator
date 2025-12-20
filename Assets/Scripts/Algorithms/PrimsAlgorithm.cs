using System.Collections.Generic;
using System.Linq;
using Assets.Scripts.Core;
using Assets.Scripts.Shared.Enums;
using Assets.Scripts.Shared.Interfaces;

namespace Assets.Scripts.Algorithms
{
    /// <summary>
    /// Randomized Prim's algorithm (minimum spanning tree style) for perfect maze generation.
    ///
    /// Produces a perfect maze (spanning tree): no loops and no inaccessible areas.
    /// Works for any topology via CellBase.Neighbors + Link().
    /// </summary>
    public class PrimsAlgorithm : AlgorithmBase
    {
        public override AlgorithmType Type => AlgorithmType.Prims;
        public override string DisplayName => "Prim's Algorithm";

        protected override void ExecuteAlgorithm(IMazeTopology topology)
        {
            // Start at a random cell.
            CellBase start = topology.GetRandomCell(Random);
            if (start == null) return;

            start.Visited = true;

            var frontier = new List<CellBase>();
            var inFrontier = new HashSet<int>();

            void AddFrontierFrom(CellBase cell)
            {
                foreach (var n in cell.GetUnvisitedNeighbors())
                {
                    if (n == null) continue;
                    if (inFrontier.Add(n.Id))
                        frontier.Add(n);
                }
            }

            AddFrontierFrom(start);

            while (frontier.Count > 0)
            {
                CellBase cell = GetRandomElement(frontier);
                frontier.Remove(cell);
                inFrontier.Remove(cell.Id);

                // Connect this frontier cell to a random visited neighbor.
                var visitedNeighbors = cell.Neighbors.Where(n => n != null && n.Visited).ToList();
                CellBase neighbor = GetRandomElement(visitedNeighbors);
                if (neighbor == null)
                    continue;

                cell.Link(neighbor);
                cell.Visited = true;

                AddFrontierFrom(cell);
            }
        }
    }
}
