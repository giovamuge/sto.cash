using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace StoCash.Infrastructure.Persistence;

/// <summary>
/// Bumps the row version of every modified entity that has one, on every save.
///
/// The version is a shadow property and a concurrency token
/// (<see cref="PropertyName"/>, configured per entity): an UPDATE matches only
/// the version it read, so of two writers that loaded the same row the second
/// fails with <see cref="DbUpdateConcurrencyException"/> instead of silently
/// overwriting the first. SQLite has no rowversion column, and doing it here
/// rather than in each domain transition means no transition can forget it.
/// Bulk updates (ExecuteUpdate) bypass this and must bump it themselves.
/// </summary>
public sealed class RowVersionInterceptor : SaveChangesInterceptor
{
	public const string PropertyName = "Version";

	public static RowVersionInterceptor Instance { get; } = new();

	private RowVersionInterceptor() { }

	public override InterceptionResult<int> SavingChanges(
		DbContextEventData eventData,
		InterceptionResult<int> result
	)
	{
		Bump(eventData.Context);
		return result;
	}

	public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
		DbContextEventData eventData,
		InterceptionResult<int> result,
		CancellationToken cancellationToken = default
	)
	{
		Bump(eventData.Context);
		return ValueTask.FromResult(result);
	}

	private static void Bump(DbContext? context)
	{
		if (context is null)
		{
			return;
		}

		foreach (var entry in context.ChangeTracker.Entries())
		{
			if (
				entry.State != EntityState.Modified
				|| entry.Metadata.FindProperty(PropertyName) is null
			)
			{
				continue;
			}

			var version = entry.Property(PropertyName);
			version.CurrentValue = (long)version.OriginalValue! + 1;
		}
	}
}
