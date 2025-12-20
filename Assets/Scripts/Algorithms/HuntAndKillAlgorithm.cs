using System.Collections.Generic;
using System.Linq;
using Assets.Scripts.Core;
using Assets.Scripts.Shared.Enums;
using Assets.Scripts.Shared.Interfaces;

namespace Assets.Scripts.Algorithms
{
    /// <summary>
    /// Hunt-and-Kill maze generation algorithm (often described as "hunt and kill" or "search and kill").
    ///
    /// Properties:
    /// - Generates a perfect maze (spanning tree): no loops, no inaccessible areas.
    /// - Topology-agnostic: uses CellBase.Neighbors / GetUnvisitedNeighbors() / Link().
    ///
    /// Steps:
    /// 1) Pick a random starting cell.
    /// 2) Random-walk ("kill") until reaching a dead end.
    /// 3) "Hunt" for an unvisited cell that has at least one visited neighbor; link to a visited neighbor.
    /// 4) Repeat until all cells are visited.
    /// </summary>
    public class HuntAndKillAlgorithm : AlgorithmBase
    {
        public override AlgorithmType Type => AlgorithmType.HuntAndKill;
        public override string DisplayName => "Hunt-and-Kill";

        protected override void ExecuteAlgorithm(IMazeTopology topology)
        {
            foreach (var _ in ExecuteAlgorithmSteps(topology)) { }
        }

        protected override IEnumerable<MazeStep> ExecuteAlgorithmSteps(IMazeTopology topology)
        {
            if (topology == null) yield break;

            CellBase current = topology.GetRandomCell(Random);
            if (current == null) yield break;

            current.Visited = true;

            while (true)
            {
                var unvisitedNeighbors = current.GetUnvisitedNeighbors().ToList();
                if (unvisitedNeighbors.Count > 0)
                {
                    var next = GetRandomElement(unvisitedNeighbors);
                    current.Link(next);
                    next.Visited = true;

                    yield return new MazeStep(current, next);

                    current = next;
                    continue;
                }

                CellBase hunted = null;
                CellBase visitedNeighbor = null;

                foreach (var cell in topology.Cells)
                {
                    if (cell == null || cell.Visited) continue;

                    foreach (var n in cell.Neighbors)
                    {
                        if (n == null || !n.Visited) continue;
                        hunted = cell;
                        visitedNeighbor = n;
                        break;
                    }

                    if (hunted != null) break;
                }

                if (hunted == null)
                    break;

                hunted.Link(visitedNeighbor);
                hunted.Visited = true;

                yield return new MazeStep(visitedNeighbor, hunted);

                current = hunted;
            }
        }
    }
}
