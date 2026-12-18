// The renderer and text caches are single-threaded by design (one game, one UI thread), so tests run one at a time.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
