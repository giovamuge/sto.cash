using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Notifications;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Mailboxes;

internal static class NotificationSourceDeletion
{
	/// <summary>
	/// Deletes the sources the query selects together with their extraction
	/// templates, children first. Callers run it inside their own transaction
	/// and deal with whatever points at a source (payout accounts) themselves.
	/// </summary>
	public static async Task<int> DeleteWithTemplatesAsync(
		this StoCashDbContext dbContext,
		IQueryable<NotificationSource> sources,
		CancellationToken cancellationToken
	)
	{
		await dbContext
			.ExtractionTemplates.Where(template =>
				sources.Any(source => source.Id == template.NotificationSourceId)
			)
			.ExecuteDeleteAsync(cancellationToken);
		return await sources.ExecuteDeleteAsync(cancellationToken);
	}
}
