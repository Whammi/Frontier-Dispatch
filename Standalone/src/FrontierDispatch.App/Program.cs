using System;
using System.Diagnostics;
using FrontierDispatch.Core;

// Entry point: dispatch to the appropriate workload or run the small sanity check.
if (args.Length > 0 && args[0] == "--baseline")
{
    RunBaseline();
    return;
}

if (args.Length > 0 && args[0] == "--routes")
{
    RunRouteWorkload();
    return;
}

WorldData world = SampleWorldFactory.CreateSmall();
var queries = new WorldQueries(world);

Console.WriteLine("Frontier Dispatch - assignment starter");
Console.WriteLine($"Small demo locations: {world.Locations.Count}");
Console.WriteLine($"Find 734: {queries.FindLocationById(734)?.Name ?? "missing"}");
Console.WriteLine();
Console.WriteLine("Run with --baseline to record the supplied baseline workload.");
Console.WriteLine("Run with --routes  to record the route-finder workload.");

/// <summary>
/// Route-finder performance workload.
/// Creates a medium-sized world once, builds a single shared WorldQueries instance,
/// then issues many route requests. Each request still constructs its own DijkstraRouteFinder
/// (so that concurrent use would remain safe), but all finders reuse the same WorldQueries.
/// This matches the optimisation described in the report: the expensive lookup structures
/// are built only once instead of once per request.
/// </summary>
static void RunRouteWorkload()
{
    WorldData world = WorldDatasetFactory.CreateMedium();
    int locationCount = world.Locations.Count;

    const int routeRequests = 200;

    // Warm-up call so that any first-time JIT / allocation effects are outside the measured loop.
    new DijkstraRouteFinder(world).FindRoute(0, locationCount - 1);

    long checksum = 0;

    // Important measurement ordering (see Development reflection):
    // Create the Stopwatch *before* reading the allocation counter.
    // Constructing a Stopwatch allocates a small object on the heap; if that allocation
    // were counted inside the measured region it would distort the results.
    var sw = Stopwatch.StartNew();
    long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

    // Shared WorldQueries – built once and reused by every finder.
    var sharedQueries = new WorldQueries(world);

    for (int i = 0; i < routeRequests; ++i)
    {
        // Deterministic start/goal pairs so that checksums remain stable across runs.
        int start = (i * 997) % locationCount;
        int goal = (i * 7919 + 1234) % locationCount;

        // New finder per request (safe for concurrent use), but sharing the same WorldQueries.
        var finder = new DijkstraRouteFinder(sharedQueries);
        RouteResult result = finder.FindRoute(start, goal);

        checksum += result.TotalCost;
    }

    sw.Stop();
    long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

    Console.WriteLine("Route-finder workload (new finder per request, shared WorldQueries)");
    Console.WriteLine($"Locations: {locationCount}");
    Console.WriteLine($"Connections: {world.Connections.Count}");
    Console.WriteLine($"Route requests: {routeRequests}");
    Console.WriteLine($"Elapsed: {sw.Elapsed.TotalMilliseconds:F4} ms");
    Console.WriteLine($"Per request: {sw.Elapsed.TotalMilliseconds / routeRequests:F4} ms");
    Console.WriteLine($"Allocated: {allocatedBytes / 1024.0:F1} KB");
    Console.WriteLine($"Checksum: {checksum}");
}

/// <summary>
/// Baseline world-query workload.
/// Measures three distinct phases:
///   1. World construction
///   2. WorldQueries preparation (building the dictionary + adjacency list)
///   3. Repeated look-ups (FindLocationById + FindOutgoingConnections)
/// Allocation measurement is performed only around the query loop and uses the same
/// careful ordering described above.
/// </summary>
static void RunBaseline()
{
    // Phase 1 – build the world data.
    var worldBuildStopwatch = Stopwatch.StartNew();
    WorldData world = WorldDatasetFactory.CreateMedium();
    worldBuildStopwatch.Stop();

    // Phase 2 – construct WorldQueries (builds the lookup structures once).
    var preparationStopwatch = Stopwatch.StartNew();
    var queries = new WorldQueries(world);
    preparationStopwatch.Stop();

    // The checksum is a simple, stable sanity check that the workload still
    // produces equivalent results after implementation changes.
    int checksum = 0;

    const int iterations = 5000;

    // Phase 3 – the actual query loop.
    // Again: create the Stopwatch before reading the allocation counter.
    var questionsStopwatch = Stopwatch.StartNew();
    long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

    for (int i = 0; i < iterations; ++i)
    {
        // Deterministically visit many different location IDs rather than
        // repeatedly querying the same location. This exercises the lookup
        // structures across the whole world.
        int id = (i * 997) % world.Locations.Count;

        Location? location = queries.FindLocationById(id);
        checksum += location?.Id ?? 0;
        checksum += queries.FindOutgoingConnections(id).Count;
    }

    questionsStopwatch.Stop();
    long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

    Console.WriteLine("Baseline world-query workload");
    Console.WriteLine($"Locations: {world.Locations.Count}");
    Console.WriteLine($"Connections: {world.Connections.Count}");
    Console.WriteLine($"Iterations: {iterations}");
    Console.WriteLine($"World build Elapsed: {worldBuildStopwatch.Elapsed.TotalMilliseconds:F4} ms");
    Console.WriteLine($"Preparation Elapsed: {preparationStopwatch.Elapsed.TotalMilliseconds:F4} ms");
    Console.WriteLine($"Questions Elapsed: {questionsStopwatch.Elapsed.TotalMilliseconds:F4} ms");
    Console.WriteLine($"Allocated: {allocatedBytes} Bytes");
    Console.WriteLine($"Checksum: {checksum}");
    Console.WriteLine("Absolute time varies by machine. Keep this result for before/after comparison.");
}