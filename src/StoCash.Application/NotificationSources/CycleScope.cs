namespace StoCash.Application.NotificationSources;

/// <summary>
/// One ingestion cycle's <see cref="NotificationSourceScope"/>, loaded the
/// first time anyone asks and handed to everyone after. The mailbox reader
/// needs it to decide which mail is worth fetching and the runner needs it to
/// process what was fetched; asking twice would read every tenant's sources
/// twice.
///
/// Lazy, because most cycles of an idle system find no mail and never need it.
/// A cycle is sequential, so there is no locking here.
/// </summary>
public sealed class CycleScope(NotificationSourceResolver resolver)
{
	private NotificationSourceScope? _scope;

	public async Task<NotificationSourceScope> GetAsync(CancellationToken cancellationToken) =>
		_scope ??= await resolver.LoadScopeAsync(cancellationToken);
}
