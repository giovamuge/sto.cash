using StoCash.Application.Configuration;

namespace StoCash.Api.Contracts;

/// <param name="LastIngestedAt">
/// When the mailbox checkpoint last advanced — that is, when a message was
/// last actually processed. Null when no mailbox has been polled yet, which is
/// the normal state before IMAP is configured.
/// </param>
/// <param name="DeploymentMode">
/// Whether mail reaches this instance through a customer's forwarding filter
/// (Cloud) or straight from the operator's own mailbox (SelfHosted). The
/// console needs it to know which onboarding steps exist at all.
/// </param>
public sealed record IngestionStatusResponse(
	DateTimeOffset? LastIngestedAt,
	DeploymentMode DeploymentMode
);
