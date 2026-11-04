using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace StoCash.Infrastructure.Persistence;

/// <summary>
/// Whether a save failed because a unique index refused the row. A
/// check-then-insert is only a hint — two requests can both pass the check —
/// so the index is the rule, and this is how a caller tells its refusal from
/// a fault and answers with an outcome instead of a 500.
/// </summary>
public static class UniqueViolation
{
	private const int SqliteConstraintUnique = 2067;
	private const int SqliteConstraintPrimaryKey = 1555;

	public static bool IsUniqueViolation(this DbUpdateException exception) =>
		exception.InnerException
			is SqliteException
			{
				SqliteExtendedErrorCode: SqliteConstraintUnique or SqliteConstraintPrimaryKey,
			};
}
