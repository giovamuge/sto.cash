using StoCash.Application.Messaging;
using StoCash.Application.NotificationSources;

namespace StoCash.Application.Abstractions;

/// <summary>
/// Extracts a <see cref="PaymentNotification"/> from an
/// <see cref="EmailMessage"/>. Implementations must be deterministic. An
/// AI-based parser may be introduced later behind this same port, but no
/// parser may itself decide that a payment is Paid.
///
/// The caller resolves which source (if any) the message's sender matches and
/// passes it in with the labels its templates give — compiled once per cycle,
/// not per message — so a source can override where its amount/IBAN/token/
/// debtor live without the parser needing database access. With no match (a
/// verification probe, an unconfigured sender) the parser falls back to its
/// built-in generic extraction.
/// </summary>
public interface IEmailParser
{
	PaymentNotification? Parse(EmailMessage message, NotificationSourceMatch? match = null);
}
