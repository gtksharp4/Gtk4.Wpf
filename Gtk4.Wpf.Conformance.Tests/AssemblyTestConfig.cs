using Xunit;

// The dispatcher bridges are static, so tests run one at a time.
[assembly: CollectionBehavior(DisableTestParallelization = true, MaxParallelThreads = 1)]
