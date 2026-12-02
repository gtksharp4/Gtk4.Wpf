using Xunit;

// GTK is not thread-safe; tests run one at a time on the fixture's thread.
[assembly: CollectionBehavior(DisableTestParallelization = true, MaxParallelThreads = 1)]
