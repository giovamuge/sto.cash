using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace StoCash.Infrastructure.Persistence;

/// <summary>
/// Enables `dotnet ef migrations` to create a DbContext at design time,
/// without running the full application host.
/// </summary>
public sealed class StoCashDbContextFactory : IDesignTimeDbContextFactory<StoCashDbContext>
{
	public StoCashDbContext CreateDbContext(string[] args)
	{
		var optionsBuilder = new DbContextOptionsBuilder<StoCashDbContext>();
		optionsBuilder.UseSqlite("Data Source=stocash.db");
		return new StoCashDbContext(optionsBuilder.Options);
	}
}
