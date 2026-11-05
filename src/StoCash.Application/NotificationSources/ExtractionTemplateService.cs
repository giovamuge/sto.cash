using Microsoft.EntityFrameworkCore;
using StoCash.Application.Validation;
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
	/// <summary>The same, with input a domain guard refuses returned as a result instead of thrown.</summary>
	public Task<Validated<ExtractionTemplate?>> TryCreateAsync(
		Guid ownerUserId,
		Guid notificationSourceId,
		string name,
		string bodyText,
		CancellationToken cancellationToken = default
	) =>
		Validated.RunAsync(() =>
			CreateAsync(ownerUserId, notificationSourceId, name, bodyText, cancellationToken)
		);

	/// <summary>
	/// The owner is part of every lookup: a template hangs off a notification
	/// source, so reaching one means proving the source is yours. Otherwise a
	/// source id would be enough to read or change another account's parsing
	/// configuration.
	/// </summary>
	public async Task<ExtractionTemplate?> CreateAsync(
		Guid ownerUserId,
		Guid notificationSourceId,
		string name,
		string bodyText,
		CancellationToken cancellationToken = default
	)
	{
		var sourceExists = await dbContext.NotificationSources.AnyAsync(
			source => source.Id == notificationSourceId && source.OwnerUserId == ownerUserId,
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

	/// <summary>The templates of one of the owner's sources, oldest first.</summary>
	public async Task<IReadOnlyList<ExtractionTemplate>> ListAsync(
		Guid ownerUserId,
		Guid notificationSourceId,
		CancellationToken cancellationToken = default
	)
	{
		return await dbContext
			.ExtractionTemplates.Where(template =>
				template.NotificationSourceId == notificationSourceId
				&& dbContext.NotificationSources.Any(source =>
					source.Id == notificationSourceId && source.OwnerUserId == ownerUserId
				)
			)
			.OrderBy(template => template.CreatedAt)
			.ThenBy(template => template.Id)
			.ToListAsync(cancellationToken);
	}

	public async Task<bool> DeleteAsync(
		Guid ownerUserId,
		Guid templateId,
		CancellationToken cancellationToken = default
	)
	{
		var deleted = await dbContext
			.ExtractionTemplates.Where(template =>
				template.Id == templateId
				&& dbContext.NotificationSources.Any(source =>
					source.Id == template.NotificationSourceId && source.OwnerUserId == ownerUserId
				)
			)
			.ExecuteDeleteAsync(cancellationToken);

		return deleted > 0;
	}
}
