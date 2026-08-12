namespace StoCash.Infrastructure.Persistence.Auth;

/// <summary>
/// One forward schema step, identified by a name that never changes once it
/// has shipped — the identifier is what records the step as applied, so
/// renaming one would re-run it against a database that already has it.
/// </summary>
/// <param name="Id">Stable identifier, ordered by convention (date prefix).</param>
/// <param name="Sql">Statements to run, applied as a single transaction.</param>
public readonly record struct SqlMigration(string Id, string Sql);
