namespace StoCash.Domain.Notifications;

/// <summary>
/// A user-configured, real (self-anonymized) example of one notification
/// variant a <see cref="NotificationSource"/> sends, e.g. "bonifico
/// istantaneo" vs "bonifico SEPA" from the same bank. BodyText carries
/// {{amount}}/{{iban}}/{{token}}/{{debtor}} placeholders marking where those
/// fields appear; the Application layer (ExtractionTemplateCompiler) derives
/// a label for each from its preceding text — this class only stores the raw
/// configuration and enforces basic shape, not placeholder syntax (that needs
/// Regex machinery kept out of the Domain).
///
/// A source can have several of these; the parser pools all of them rather
/// than picking "the one right template" for an incoming message.
/// </summary>
public sealed class ExtractionTemplate
{
	public const int MaxBodyTextLength = 4000;

	public Guid Id { get; private set; }
	public Guid NotificationSourceId { get; private set; }
	public string Name { get; private set; } = string.Empty;
	public string BodyText { get; private set; } = string.Empty;
	public DateTimeOffset CreatedAt { get; private set; }

	private ExtractionTemplate() { }

	public static ExtractionTemplate Create(
		Guid notificationSourceId,
		string name,
		string bodyText,
		DateTimeOffset now
	)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			throw new ArgumentException("Name is required.", nameof(name));
		}

		if (string.IsNullOrWhiteSpace(bodyText))
		{
			throw new ArgumentException("Body text is required.", nameof(bodyText));
		}

		if (bodyText.Length > MaxBodyTextLength)
		{
			throw new ArgumentException(
				$"Body text must be at most {MaxBodyTextLength} characters.",
				nameof(bodyText)
			);
		}

		return new ExtractionTemplate
		{
			Id = Guid.NewGuid(),
			NotificationSourceId = notificationSourceId,
			Name = name.Trim(),
			BodyText = bodyText,
			CreatedAt = now,
		};
	}
}
