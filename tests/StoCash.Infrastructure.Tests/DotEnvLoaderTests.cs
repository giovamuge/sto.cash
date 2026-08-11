namespace StoCash.Infrastructure.Tests;

public class DotEnvLoaderTests : IDisposable
{
	private readonly string _tempDirectory = Directory
		.CreateTempSubdirectory("stocash-dotenv-tests")
		.FullName;
	private const string VariableName = "STOCASH_TEST_DOTENV_VAR";

	[Fact]
	public void Load_SetsEnvironmentVariablesFromFile()
	{
		File.WriteAllText(
			Path.Combine(_tempDirectory, ".env"),
			$"""
			# a comment, and a blank line below

			{VariableName}=hello world
			"""
		);

		DotEnvLoader.Load(startDirectory: _tempDirectory);

		Assert.Equal("hello world", Environment.GetEnvironmentVariable(VariableName));
	}

	[Fact]
	public void Load_DoesNotOverwriteAnAlreadySetVariable()
	{
		Environment.SetEnvironmentVariable(VariableName, "from-process-env");
		File.WriteAllText(Path.Combine(_tempDirectory, ".env"), $"{VariableName}=from-dotenv-file");

		DotEnvLoader.Load(startDirectory: _tempDirectory);

		Assert.Equal("from-process-env", Environment.GetEnvironmentVariable(VariableName));
	}

	[Fact]
	public void Load_DoesNothing_WhenNoEnvFileIsFound()
	{
		DotEnvLoader.Load(startDirectory: _tempDirectory);

		Assert.Null(Environment.GetEnvironmentVariable(VariableName));
	}

	public void Dispose()
	{
		Environment.SetEnvironmentVariable(VariableName, null);
		Directory.Delete(_tempDirectory, recursive: true);
	}
}
