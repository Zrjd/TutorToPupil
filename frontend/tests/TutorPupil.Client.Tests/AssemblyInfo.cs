using Xunit;

// I18n keeps the active language in static state; tests must not switch it in parallel.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
