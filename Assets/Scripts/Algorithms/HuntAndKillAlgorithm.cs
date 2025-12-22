using System.Collections.Generic;
using Assets.Scripts.Core;
using Assets.Scripts.Shared.Enums;
using Assets.Scripts.Shared.Interfaces;

namespace Assets.Scripts.Algorithms
{
    /// <summary>
    /// Hunt-and-Kill maze generation algorithm.
    ///
    /// Steps:
    /// 1) Pick a random starting cell.
    /// 2) Random-walk ("kill") until reaching a dead end.
    /// 3) "Hunt" for an unvisited cell that has at least one visited neighbor; link to a visited neighbor.
    /// 4) Repeat until all cells are visited.
    /// </summary>
    public class HuntAndKillAlgorithm : AlgorithmBase
    {
        // Pooled list to avoid LINQ allocations in hot paths
        private readonly List<CellBase> tempUnvisitedNeighbors = new(8);

        // Track where the last hunt left off to avoid rescanning visited cells
        private int lastHuntIndex;

        public override AlgorithmType Type => AlgorithmType.HuntAndKill;
        public override string DisplayName => "Hunt-and-Kill";

        protected override void ExecuteAlgorithm(IMazeTopology topology)
        {
            foreach (var step in ExecuteAlgorithmSteps(topology)) { }
        }

        protected override IEnumerable<MazeStep> ExecuteAlgorithmSteps(IMazeTopology topology)
        {
            if (topology == null) yield break;

            CellBase current = topology.GetRandomCell(Random);
            if (current == null) yield break;

            current.Visited = true;
            lastHuntIndex = 0; // Reset hunt tracking for new generation

            while (true)
            {
                // Kill phase: random walk from current cell
                var nextCell = PerformKillPhase(current, out var from, out var to);
                if (nextCell != null)
                {
                    yield return new MazeStep(from, to);
                    current = nextCell;
                    continue;
                }

                // Hunt phase: find unvisited cell with visited neighbor
                var (hunted, visitedNeighbor) = PerformHuntPhase(topology);
                if (hunted == null) break;

                hunted.Link(visitedNeighbor);
                hunted.Visited = true;

                yield return new MazeStep(visitedNeighbor, hunted);

                current = hunted;
            }
        }

        /// <summary>
        /// Kill phase: attempts to move to an unvisited neighbor.
        /// Returns the next cell if found, null if dead end.
        /// </summary>
        private CellBase PerformKillPhase(CellBase current, out CellBase from, out CellBase to)
        {
            tempUnvisitedNeighbors.Clear();

            foreach (var n in current.GetUnvisitedNeighbors())
                tempUnvisitedNeighbors.Add(n);
            
            if (tempUnvisitedNeighbors.Count > 0)
            {
                var next = GetRandomElement(tempUnvisitedNeighbors);
                current.Link(next);
                next.Visited = true;

                from = current;
                to = next;
                return next;
            }

            from = null;
            to = null;
            return null;
        }

        /// <summary>
        /// Hunt phase: scans for an unvisited cell that has at least one visited neighbor.
        /// Starts from lastHuntIndex to avoid rescanning cells that are already visited.
        /// Returns (huntedCell, visitedNeighbor) or (null, null) if all cells are visited.
        /// </summary>
        private (CellBase hunted, CellBase visitedNeighbor) PerformHuntPhase(IMazeTopology topology)
        {
            int cellCount = topology.CellCount;

            // Start scanning from where we left off
            for (int i = lastHuntIndex; i < cellCount; i++)
            {
                var cell = topology.GetCell(i);
                if (cell == null || cell.Visited)
                {
                    // Skip visited cells; next hunt can start after this
                    if (cell != null && cell.Visited && i == lastHuntIndex)
                        lastHuntIndex = i + 1;
                    continue;
                }

                foreach (var n in cell.Neighbors)
                {
                    if (n == null || !n.Visited) continue;

                    // Found an unvisited cell with a visited neighbor
                    return (cell, n);
                }
            }

            return (null, null);
        }
    }
}
