namespace StoCash.Domain.Payments;

/// <summary>
/// Something that happened on a payment's public page.
///
/// The person triggering these is the payer, who has no account and agreed to
/// nothing. So an event records only *what* happened and *when* — never an IP
/// address, a user agent, or anything else identifying a device. That is a
/// deliberate limit, not an omission: the owner wants to know their link was
/// opened, which this answers, and does not need to know who from.
///
/// Recording is best-effort and carries no meaning for reconciliation. An
/// "opened" event says a page was rendered, never that money moved.
/// </summary>
public sealed class PaymentLinkEvent
{
	/// <summary>
	/// How many a payment keeps. The page that records them is open to anyone
	/// holding the token, so without a ceiling one link could be made to grow
	/// the table, and the owner's activity, without limit. Later ones are dropped.
	/// </summary>
	public const int MaxPerPayment = 100;

	public Guid Id { get; private set; }
	public Guid PaymentId { get; private set; }
	public PaymentLinkEventKind Kind { get; private set; }

	/// <summary>
	/// Which method the payer chose, for a <see cref="PaymentLinkEventKind.MethodSelected"/>
	/// event. Null for every other kind.
	/// </summary>
	public PaymentMethod? Method { get; private set; }

	public DateTimeOffset OccurredAt { get; private set; }

	private PaymentLinkEvent() { }

	public static PaymentLinkEvent Record(
		Guid paymentId,
		PaymentLinkEventKind kind,
		DateTimeOffset now,
		PaymentMethod? method = null
	)
	{
		if (paymentId == Guid.Empty)
		{
			throw new ArgumentException("A payment is required.", nameof(paymentId));
		}

		// A selection with no method named is not a usable record, and a
		// method attached to anything else is noise.
		if (kind == PaymentLinkEventKind.MethodSelected && method is null)
		{
			throw new ArgumentException(
				"A method-selected event must name the method.",
				nameof(method)
			);
		}

		return new PaymentLinkEvent
		{
			Id = Guid.NewGuid(),
			PaymentId = paymentId,
			Kind = kind,
			Method = kind == PaymentLinkEventKind.MethodSelected ? method : null,
			OccurredAt = now,
		};
	}

	/// <summary>
	/// Rebuilds an event from stored columns. See
	/// <see cref="Identity.User.Rehydrate"/> for why this door exists.
	/// </summary>
	public static PaymentLinkEvent Rehydrate(
		Guid id,
		Guid paymentId,
		PaymentLinkEventKind kind,
		PaymentMethod? method,
		DateTimeOffset occurredAt
	) =>
		new()
		{
			Id = id,
			PaymentId = paymentId,
			Kind = kind,
			Method = method,
			OccurredAt = occurredAt,
		};
}
