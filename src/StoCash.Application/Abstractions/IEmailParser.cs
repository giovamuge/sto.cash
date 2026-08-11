using StoCash.Application.Messaging;
using StoCash.Domain.Notifications;

namespace StoCash.Application.Abstractions;

/// <summary>
/// Extracts a <see cref="PaymentNotification"/> from an
/// <see cref="EmailMessage"/>. Implementations must be deterministic. An
/// AI-based parser may be introduced later behind this same port, but no
/// parser may itself decide that a payment is Paid.
///
/// The caller resolves which <see cref="NotificationSource"/> (if any) the
/// message's sender matches, and that source's templates, and passes both in
/// — so a source can override where its amount/IBAN/token/debtor live without
/// the parser needing database access. Both are null/empty when no source
/// matched (e.g. a verification probe, or an unconfigured sender), and the
/// parser falls back to its built-in generic extraction.
/// </summary>
public interface IEmailParser
{
	PaymentNotification? Parse(
		EmailMessage message,
		NotificationSource? source = null,
		IReadOnlyList<ExtractionTemplate>? templates = null
	);
}
