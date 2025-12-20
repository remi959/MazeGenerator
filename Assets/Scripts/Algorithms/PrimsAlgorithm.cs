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
            foreach (var _ in ExecuteAlgorithmSteps(topology)) { }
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

                var visitedNeighbors = cell.Neighbors.Where(n => n != null && n.Visited).ToList();
                CellBase neighbor = GetRandomElement(visitedNeighbors);
                if (neighbor == null)
                    continue;

                cell.Link(neighbor);
                cell.Visited = true;
                AddFrontierFrom(cell);

                yield return new MazeStep(neighbor, cell);
            }
        }
    }
}
