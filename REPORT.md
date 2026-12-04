# REPORT.md - Individual Assignment

Keep this concise and specific to your implementation.

## 1. Initial analysis

- How are locations and connections represented in the baseline?
In the starter code, locations and connections are held in two simple arrays: an array of Location objects that act as the nodes, and an array of Connection objects that act as the directed edges.

- Which operations appear frequent?
The two methods called most often are FindOutgoingConnections and FindLocationByID, both defined in WorldQueries.cs. They are invoked once for every connection and every location in the world, and each performs a complete linear scan of its respective array.

- Which operation(s) do you predict may scale poorly?
Because both methods walk the entire array on every call, their cost grows linearly with world size multiplied by the number of queries. FindOutgoingConnections is especially problematic: it examines every edge even though no location has more than four outgoing connections, and it also allocates a brand-new list each time it is called.

- What will you investigate first?
My first step will be to replace the linear scan inside FindOutgoingConnections with an adjacency-list representation. Connections will be grouped by their source location once, when the world is prepared. This should give the biggest immediate gain, because the current code repeatedly scans the whole edge set only to return a handful of results. A modest amount of extra memory is required for the adjacency structure, but every subsequent look-up becomes far cheaper. I expect to apply a similar dictionary-based improvement to FindLocationByID.

## 2. Data representation

(Describe important changes/retained choices, operations affected, and time/memory trade-offs.)

I added two auxiliary lookup structures inside WorldQueries. Both structures are built exactly once in the constructor, before any queries begin.

FindLocationById now performs a dictionary look-up keyed by location ID. The average-case cost drops from O(V) to O(1).

FindOutgoingConnections stores an adjacency list: a dictionary whose keys are location IDs and whose values are the lists of outgoing connections belonging to those locations. Retrieval is therefore O(1 + d) instead of O(E), where d is the out-degree of the queried location.

Constructing the two structures requires O(V + E) time and O(V + E) additional memory; only references to the existing objects are stored. Because the same queries are executed thousands of times, the one-time construction cost is easily recovered.

## 3. Algorithms and adaptation

(Explain your route finder at a useful high level and how the travel-budget query adapts the same ideas.)

The path-finding routine is a standard implementation of Dijkstra’s algorithm. It returns the cheapest route from a chosen start location to a chosen goal. When the two locations are identical it immediately returns a route containing only that location and a cost of zero.

Otherwise the algorithm repeatedly extracts the currently cheapest reachable location from a binary min-heap. For each extracted location it inspects the neighbouring locations. A neighbour is inserted into the heap (and the dictionaries bestCost and cameFrom are updated) whenever a strictly cheaper path to it has been found. Entries that have already been superseded by a cheaper path are ignored.

As soon as the goal itself is extracted, the path is reconstructed by following the cameFrom links backwards from the goal to the start and then reversing the resulting sequence. Early termination is correct because any path discovered later cannot be cheaper. If the heap empties without the goal ever being reached, the method returns a RouteResult whose Found flag is false and whose route list is empty.

ReachabilityQuery re-uses the same search framework. The sole differences are that there is no designated goal and that a budget constraint is enforced: a neighbour is recorded only when its cost does not exceed maxTravelCost. Consequently the heap never contains nodes beyond the budget and eventually drains by itself. The method simply returns the final contents of bestCost; path reconstruction is unnecessary.

## 4. Complexity

| Operation | Your representation/algorithm | Complexity | Short explanation |
| --- | --- | --- | --- |
| Find location by ID | Dictionary keyed by integer ID | O(1) average | Direct hash-table look-up after a one-time construction cost. |
| Get outgoing connections | Adjacency list (dictionary of lists) | O(1 + d) | Constant-time retrieval of the list belonging to a location, followed by a linear walk of its d edges. |
| Priority queue enqueue | Binary min-heap stored in a List | O(log n) | Append the element and sift it upward; the heap height is logarithmic. |
| Priority queue dequeue-min | Binary min-heap stored in a List | O(log n) | Replace the root with the last element and sift it downward. |
| Route finding | Dijkstra using the binary heap | O((V + E) log V) | Each vertex is extracted at most once; each edge may cause an insertion; every heap operation costs O(log V). |

## 5. Correctness and testing

(Important tests/edge cases and what they demonstrate.)

PriorityQueue_DequeueAll_ReturnsItemsInAscendingPriorityOrder inserts twelve items with mixed and duplicate priorities, then extracts them all. The sequence emerges in non-decreasing order and the queue is left empty, confirming that the heap invariant holds under heavy use.

Dijkstra_PrefersCheaperRouteWithMoreSteps constructs a small graph in which the direct edge from 0 to 2 costs 10 while the two-edge path via 1 costs only 5. The finder returns cost 5 and the route [0, 1, 2], demonstrating both optimality and correct path reconstruction.

Reachability_LocationCostingExactlyBudget_IsIncluded verifies that a location whose cheapest cost equals the supplied budget is included while a location whose cost exceeds the budget is excluded.

Dijkstra_SharedWorldQueries_GivesSameRoutesAsOwnWorldQueries runs twenty fixed start/goal pairs on the medium world and shows that a finder that builds its own WorldQueries produces identical results, costs and routes to a finder that receives a shared instance, proving that the sharing optimisation does not alter observable behaviour.

## 6. Performance investigation

(Record reproducible before/after measurements for loading/preparation, repeated runtime work, and relevant allocation behavior. Explain what changed and why.)

Average results of the baseline world-query workload.

| Measurement |	Before (starter) | After |
| --- | --- | --- |
| World construction | 1.3894 ms | 1.3408 ms | 
| Preparation |	0.0628 ms | 0.7023 ms |
| Query loop (5 000 iterations) | 434.4452 ms | 0.2100 ms |
| Bytes allocated during queries | 440 000 | 0 |
| Checksum | 6 267 100 | 6 267 100 |

Average results of the same workload on the large world.

| Measurement |	Before (starter) | After |
| --- | --- | --- |
| World construction | 8.1631 ms | 7.8637 ms |
| Preparation | 0.0928 ms | 19.3740 ms |
| Query loop (5 000 iterations) | 7 145.3766 ms | 0.7216 ms |
| Bytes allocated during queries | 447 976 | 0 |
| Checksum | 99 787 400 | 99 787 400 |

Average results of the route-finder workload.
| --- | --- | --- |
| Measurement | Before (fresh WorldQueries per finder) | After (shared WorldQueries) |
| Total elapsed time | 126.1680 ms | 89.5749 ms |
| Time per request | 0.6308 ms | 0.4479 ms |
| Bytes allocated | 115 352.0 KB | 42 042.2 KB |
| Checksum | 31 044 | 31 044 |

In the original baseline code both worlds allocated roughly 440 KB inside the query loop (exactly 440 000 bytes on the medium world and 447 976 bytes on the large world). Those allocations came from the temporary lists created by every call to FindOutgoingConnections. Returning a pre-built list eliminated them entirely. Combined with the dictionary used by FindLocationById, the change produced the largest measured speed-up: query time fell from 434 ms to 0.21 ms on the medium world. The price was a higher preparation cost (0.06 ms → 0.70 ms on the medium world, 0.09 ms → 19.5 ms on the large world) and the extra memory occupied by the dictionaries. For very small worlds the trade-off may not be worthwhile; its benefit becomes clear as the world grows. On the large world the original implementation slowed by a factor of approximately sixteen, while the optimised version slowed by only a factor of three.

In the route-finder workload the dominant source of allocation was the repeated construction of a WorldQueries object for every finder (200 times). Sharing a single instance reduced that overhead to one construction. Residual allocations of roughly 210 KB per search still remain; they originate from the temporary collections grown inside each FindRoute call. Keeping those collections inside the finder and clearing them between searches would risk concurrent use corrupting results, and the short-lived objects are inexpensive for the .NET garbage collector. Further reduction was therefore judged not worth the added complexity. Should worlds become substantially larger, pre-sizing the collections or replacing the dictionaries by plain arrays (feasible because location IDs form a dense range starting at zero) would be the natural next steps.

## 7. Development reflection

(Describe one bug, wrong assumption, failed approach, or surprising result and how you investigated it.)

While adding allocation measurement to the --baseline workload I observed that the query loop still reported 40 bytes even though the optimised look-ups return only existing objects. The measurement itself turned out to be the cause: the allocation counter was read before Stopwatch.StartNew(), and constructing a Stopwatch allocates a heap object that was therefore attributed to the loop. Moving the counter read after the stopwatch creation reduced the reported figure to zero, confirming the diagnosis. The same ordering was applied to the --routes workload for consistency.

## 8. Tools and AI assistance

(Briefly describe relevant assistance, if any.)

I used Google’s search tool AI mainly for explaining assignment requirements, terminology and unfamiliar fragments of code. Because reading other people’s code is still difficult for me, these explanations both accelerated the work and improved my own reading skills.

Google’s search tool AI also helped with the construction of unit tests. I had little prior experience with the baseline harness and console-driven testing, so I asked for example tests and always required an explanation of how they worked so that I could understand and adapt them.

## 9. VG extension

(Only if attempting VG: heuristic, traversal constraints, correctness, and Dijkstra/A* comparison.)

Did not attempted VG requirements.
