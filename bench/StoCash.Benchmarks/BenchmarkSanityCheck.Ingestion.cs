namespace StoCash.Benchmarks;

/// <summary>
/// An ingestion benchmark that settles nothing is measuring the cheap exits
/// (unattributable, not parseable, ambiguous), and one whose tracker is empty
/// is not measuring the growth it exists for. So: every message of the batch
/// must reach <c>Matched</c>, and the tracker must hold the whole scope plus
/// the batch afterwards.
/// </summary>
internal static partial class BenchmarkSanityCheck
{
	private static async Task<int> CheckIngestionAsync()
	{
		var failures = 0;

		foreach (var tenants in new[] { 1, 100, 1000 })
		{
			foreach (var batch in new[] { 1, 50 })
			{
				var benchmarks = new IngestionBenchmarks { Tenants = tenants, Batch = batch };
				benchmarks.Seed();
				try
				{
					var settled = await benchmarks.ProcessBatch();
					var tracked = benchmarks.Fixture.Tracked;
					var floor = (2 * tenants) + batch;

					failures += Report(
						settled == batch && tracked >= floor,
						$"ingestion, {tenants} tenants x {batch} messages",
						$"{settled}/{batch} settled, {tracked} tracked (at least {floor})"
					);
				}
				finally
				{
					benchmarks.Drop();
				}
			}
		}

		foreach (var tenants in new[] { 1, 100, 1000 })
		{
			var benchmarks = new ScopeLoadBenchmarks { Tenants = tenants };
			benchmarks.Seed();
			try
			{
				var scope = await benchmarks.LoadScope();
				var tracked = benchmarks.Fixture.Tracked;

				failures += Report(
					scope.AllSources.Count == tenants && tracked == 2 * tenants,
					$"scope load, {tenants} tenants",
					$"{scope.AllSources.Count} sources, {tracked} tracked"
				);
			}
			finally
			{
				benchmarks.Drop();
			}
		}

		return failures;
	}
}
