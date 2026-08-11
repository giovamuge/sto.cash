namespace StoCash.Infrastructure.Configuration;

/// <summary>
/// Loads KEY=VALUE pairs from a local .env file into process environment
/// variables, so they flow into configuration through ASP.NET Core's
/// standard environment variables provider (double-underscore section
/// separator, e.g. Email__Imap__Password).
///
/// Searches upward from the current directory so it works whether the app is
/// started from the repo root or from the API project directory. A variable
/// already set in the process environment (e.g. by Docker) is never
/// overwritten. Silently does nothing if no .env file is found, which is the
/// expected case in production/Docker.
/// </summary>
public static class DotEnvLoader
{
	private const int MaxParentDirectoriesSearched = 6;

	public static void Load(string fileName = ".env", string? startDirectory = null)
	{
		var directory = new DirectoryInfo(startDirectory ?? Directory.GetCurrentDirectory());

		for (var depth = 0; directory is not null && depth < MaxParentDirectoriesSearched; depth++)
		{
			var path = Path.Combine(directory.FullName, fileName);
			if (File.Exists(path))
			{
				Apply(File.ReadAllLines(path));
				return;
			}

			directory = directory.Parent;
		}
	}

	private static void Apply(string[] lines)
	{
		foreach (var rawLine in lines)
		{
			var line = rawLine.AsSpan().Trim();
			if (line.Length == 0 || line[0] == '#')
			{
				continue;
			}

			var separatorIndex = line.IndexOf('=');
			if (separatorIndex <= 0)
			{
				continue;
			}

			var key = line[..separatorIndex].Trim().ToString();
			var value = line[(separatorIndex + 1)..].Trim().Trim('"').ToString();

			if (Environment.GetEnvironmentVariable(key) is null)
			{
				Environment.SetEnvironmentVariable(key, value);
			}
		}
	}
}
