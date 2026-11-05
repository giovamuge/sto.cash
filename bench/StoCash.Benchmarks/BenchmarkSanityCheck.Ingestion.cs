namespace StoCash.Benchmarks;

/// <summary>
/// An ingestion benchmark that settles nothing is measuring the cheap exits
/// (unattributable, not parseable, ambiguous). So every message of the batch
/// must reach <c>Matched</c>. Since the scope is read without tracking, the
/// tracker must hold what the batch itself wrote and nothing of the tenants:
/// a count that grows with them is the regression this group exists to show.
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
					var ceiling = 2 * batch;

					failures += Report(
						settled == batch && tracked <= ceiling,
						$"ingestion, {tenants} tenants x {batch} messages",
						$"{settled}/{batch} settled, {tracked} tracked (at most {ceiling})"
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
					scope.AllSources.Count == tenants && tracked == 0,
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
