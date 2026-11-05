using Microsoft.EntityFrameworkCore;

namespace StoCash.Infrastructure.Persistence;

/// <summary>
/// Saving a change to a versioned row (<see cref="RowVersionInterceptor"/>)
/// when another writer may have changed it first.
/// </summary>
public static class ConcurrencyExtensions
{
	private const int MaxAttempts = 3;

	/// <summary>
	/// Applies <paramref name="apply"/> to <paramref name="entity"/> and saves.
	/// When another writer changed the row in between, the row is reloaded and
	/// the change applied again — judged against what that writer left, so a
	/// payment another writer settled reports AlreadyPaid instead of being
	/// settled twice. <paramref name="apply"/> must change only that entity:
	/// it runs again on every attempt.
	/// </summary>
	public static async Task<T> SaveResolvingConflictsAsync<T>(
		this DbContext context,
		object entity,
		Func<T> apply,
		CancellationToken cancellationToken
	)
	{
		for (var attempt = 1; ; attempt++)
		{
			var result = apply();
			try
			{
				await context.SaveChangesAsync(cancellationToken);
				return result;
			}
			catch (DbUpdateConcurrencyException) when (attempt < MaxAttempts)
			{
				await context.Entry(entity).ReloadAsync(cancellationToken);
			}
		}
	}
}
