using BenchmarkDotNet.Running;
using StoCash.Benchmarks;

// `-- --check` verifies the benchmarks exercise the branches they are named
// after; anything else goes to BenchmarkDotNet:
//
//   dotnet run -c Release --project bench/StoCash.Benchmarks -- --check
//   dotnet run -c Release --project bench/StoCash.Benchmarks -- --cold
//   dotnet run -c Release --project bench/StoCash.Benchmarks -- --filter '*'
//
// Without a filter the switcher prompts for which set to run.
if (args is ["--check", ..])
{
	return await BenchmarkSanityCheck.RunAsync();
}

if (args is ["--cold", ..])
{
	return ColdStartProbe.Run();
}

BenchmarkSwitcher.FromAssembly(typeof(SampleNotifications).Assembly).Run(args);
return 0;
