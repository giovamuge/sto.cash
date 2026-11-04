using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace StoCash.Infrastructure.Persistence;

/// <summary>
/// Whether a write failed because a unique index refused the row. A
/// check-then-insert is only a hint — two requests can both pass the check —
/// so the index is the rule, and this is how a caller tells its refusal from
/// a fault and answers with an outcome instead of a 500.
/// </summary>
public static class UniqueViolation
{
	private const int SqliteConstraintUnique = 2067;
	private const int SqliteConstraintPrimaryKey = 1555;

	/// <summary>An EF save or a plain ADO.NET command (the identity stores).</summary>
	public static bool IsUniqueViolation(this Exception exception) =>
		(exception as SqliteException ?? exception.InnerException as SqliteException)
			is { SqliteExtendedErrorCode: SqliteConstraintUnique or SqliteConstraintPrimaryKey };

	/// <summary>
	/// Adds a row that a unique index allows once, and when a concurrent
	/// request added it first, returns that one instead: the same answer the
	/// check before the insert would have given a moment later.
	/// </summary>
	public static async Task<T> AddOrGetExistingAsync<T>(
		this DbContext context,
		T entity,
		Func<CancellationToken, Task<T?>> findExisting,
		CancellationToken cancellationToken
	)
		where T : class
	{
		context.Add(entity);
		try
		{
			await context.SaveChangesAsync(cancellationToken);
			return entity;
		}
		catch (DbUpdateException ex) when (ex.IsUniqueViolation())
		{
			context.Entry(entity).State = EntityState.Detached;
			if (await findExisting(cancellationToken) is { } existing)
			{
				return existing;
			}

			throw;
		}
	}
}
