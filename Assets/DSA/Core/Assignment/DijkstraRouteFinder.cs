csharp
using System;
using System.Collections.Generic;

namespace FrontierDispatch.Core
{
    // Assignment Phase 4.

    /// <summary>
    /// Finds minimum-total-cost routes through a Frontier Dispatch world
    /// using Dijkstra's shortest-path algorithm.
    /// </summary>
    public sealed class DijkstraRouteFinder
    {
        private readonly WorldQueries _worldQueries;

        /// <summary>
        /// Constructor. Creates a route finder operating on the supplied world.
        /// </summary>
        public DijkstraRouteFinder(WorldData world)
        {
            _worldQueries = new WorldQueries(world);
        }

        /// <summary>
        /// Constructor. Creates a route finder using a pre-constructed WorldQueries instance.
        /// </summary>
        public DijkstraRouteFinder(WorldQueries worldQueries)
        {
            _worldQueries = worldQueries ?? throw new ArgumentNullException(nameof(worldQueries));
        }

        /// <summary>
        /// Finds a minimum-total-travel-cost route from the start location
        /// to the goal location.
        ///
        /// A successful RouteResult contains the route as location IDs,
        /// including both the start and goal locations.
        /// </summary>
        public RouteResult FindRoute(int startLocationId, int goalLocationId)
        {
            // Handle trivial case where start and goal are identical
            if (startLocationId == goalLocationId)
            {
                return new RouteResult(found: true, locationIds: new[] { goalLocationId }, totalCost: 0, expandedCount: 0);
            }

            var bestCost = new Dictionary<int, int>(); // Lowest known cost to each location
            var cameFrom = new Dictionary<int, int>(); // Predecessor map for path reconstruction
            var frontier = new MinPriorityQueue<(int Id, int Cost)>();

            bestCost[startLocationId] = 0;
            frontier.Enqueue((startLocationId, 0), 0);

            int expandedNodes = 0;

            while (frontier.Count > 0)
            {
                var node = frontier.Dequeue();
                var current = node.Id;
                var priority = node.Cost;

                // Skip outdated queue entries if a cheaper path was already found
                if (priority > bestCost[current])
                    continue;

                expandedNodes++;

                // Reconstruct and return the shortest path once the goal is reached
                if (current == goalLocationId)
                {
                    List<int> wayToGoal = new List<int>();
                    wayToGoal.Add(goalLocationId);

                    var step = goalLocationId;
                    while (step != startLocationId)
                    {
                        step = cameFrom[step];
                        wayToGoal.Add(step);
                    }

                    wayToGoal.Reverse();
                    return new RouteResult(found: true, locationIds: wayToGoal, totalCost: priority, expandedCount: expandedNodes);
                }

                // Outgoing edges and enqueue neighbors with improved costs
                foreach (Connection connection in _worldQueries.FindOutgoingConnections(current))
                {
                    var candidate = bestCost[current] + connection.TravelCost;

                    if (!bestCost.ContainsKey(connection.ToLocationId) || candidate < bestCost[connection.ToLocationId])
                    {
                        bestCost[connection.ToLocationId] = candidate;
                        cameFrom[connection.ToLocationId] = current;
                        frontier.Enqueue((connection.ToLocationId, candidate), candidate);
                    }
                }
            }

            // No valid route found
            return new RouteResult(found: false, locationIds: Array.Empty<int>(), totalCost: 0, expandedCount: expandedNodes);
        }
    }
}