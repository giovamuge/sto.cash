using StoCash.Domain.Notifications;

namespace StoCash.Api.Contracts;

public sealed record ExtractionTemplateResponse(
	Guid Id,
	Guid NotificationSourceId,
	string Name,
	string BodyText,
	DateTimeOffset CreatedAt
)
{
	public static ExtractionTemplateResponse FromDomain(ExtractionTemplate template) =>
		new(
			template.Id,
			template.NotificationSourceId,
			template.Name,
			template.BodyText,
			template.CreatedAt
		);
}
