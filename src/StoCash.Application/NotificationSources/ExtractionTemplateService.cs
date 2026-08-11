using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Notifications;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.NotificationSources;

/// <summary>
/// CRUD for a NotificationSource's ExtractionTemplates. Placeholder syntax is
/// validated eagerly here via <see cref="ExtractionTemplateCompiler"/> before
/// persisting, so a malformed template fails fast with a clear error rather
/// than silently never matching anything later.
/// </summary>
public sealed class ExtractionTemplateService(StoCashDbContext dbContext, TimeProvider timeProvider)
{
	public async Task<ExtractionTemplate?> CreateAsync(
		Guid notificationSourceId,
		string name,
		string bodyText,
		CancellationToken cancellationToken = default
	)
	{
		var sourceExists = await dbContext.NotificationSources.AnyAsync(
			source => source.Id == notificationSourceId,
			cancellationToken
		);

		if (!sourceExists)
		{
			return null;
		}

		ExtractionTemplateCompiler.Compile(bodyText);

		var template = ExtractionTemplate.Create(
			notificationSourceId,
			name,
			bodyText,
			timeProvider.GetUtcNow()
		);

		dbContext.ExtractionTemplates.Add(template);
		await dbContext.SaveChangesAsync(cancellationToken);

		return template;
	}

	/// <summary>
	/// Orders client-side: SQLite/EF Core cannot translate ORDER BY on a
	/// DateTimeOffset column server-side (the same limitation worked around
	/// for range comparisons in PaymentCandidateResolver).
	/// </summary>
	public async Task<IReadOnlyList<ExtractionTemplate>> ListAsync(
		Guid notificationSourceId,
		CancellationToken cancellationToken = default
	)
	{
		var templates = await dbContext
			.ExtractionTemplates.Where(template =>
				template.NotificationSourceId == notificationSourceId
			)
			.ToListAsync(cancellationToken);

		templates.Sort(static (left, right) => left.CreatedAt.CompareTo(right.CreatedAt));
		return templates;
	}

	public async Task<bool> DeleteAsync(
		Guid templateId,
		CancellationToken cancellationToken = default
	)
	{
		var deleted = await dbContext
			.ExtractionTemplates.Where(template => template.Id == templateId)
			.ExecuteDeleteAsync(cancellationToken);

		return deleted > 0;
	}
}
