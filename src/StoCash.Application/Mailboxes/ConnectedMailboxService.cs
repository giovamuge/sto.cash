using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Application.Plans;
using StoCash.Application.Validation;
using StoCash.Domain.Identity;
using StoCash.Domain.Mailboxes;
using StoCash.Domain.Notifications;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Mailboxes;

/// <summary>
/// Registering and reading the mailboxes a customer has connected.
///
/// Creation is idempotent per (owner, address): the ingest address is derived
/// from the mailbox id, so registering the same mailbox twice would hand the
/// same person two addresses for one inbox and a filter pointing at whichever
/// they happened to fetch. Returning the existing row makes that impossible.
///
/// The forwarding test lives in <c>ConnectedMailboxService.Probe.cs</c>.
/// </summary>
public sealed partial class ConnectedMailboxService(
	StoCashDbContext dbContext,
	IngestAddressFactory addresses,
	TimeProvider timeProvider,
	VerificationProbeSender probeSender,
	IOptions<DeploymentOptions> deploymentOptions,
	PlanService plans
)
{
	/// <summary>The same, with input a domain guard refuses returned as a result instead of thrown.</summary>
	public Task<Validated<ConnectedMailbox>> TryCreateAsync(
		Guid ownerUserId,
		string address,
		FilterFormat provider,
		CancellationToken cancellationToken = default
	) => Validated.RunAsync(() => CreateAsync(ownerUserId, address, provider, cancellationToken));

	public async Task<ConnectedMailbox> CreateAsync(
		Guid ownerUserId,
		string address,
		FilterFormat provider,
		CancellationToken cancellationToken = default
	)
	{
		if (string.IsNullOrWhiteSpace(address))
		{
			throw new ArgumentException("A mailbox address is required.", nameof(address));
		}

		var normalized = EmailAddress.Canonical(address);

		Task<ConnectedMailbox?> FindAsync(CancellationToken token) =>
			dbContext.ConnectedMailboxes.SingleOrDefaultAsync(
				mailbox => mailbox.OwnerUserId == ownerUserId && mailbox.Address == normalized,
				token
			);

		var existing = await FindAsync(cancellationToken);
		if (existing is not null)
		{
			return existing;
		}

		if (!await plans.CanAddMailboxAsync(ownerUserId, cancellationToken))
		{
			throw new PlanLimitException(
				"This plan has no room for another mailbox; remove one or move to Pro."
			);
		}

		if (deploymentOptions.Value.Mode == DeploymentMode.Cloud && !addresses.IsConfigured)
		{
			throw new InvalidOperationException(
				"A Cloud deployment attributes mail by ingest address; configure Ingest__Domain "
					+ "and Ingest__ServerKey before connecting mailboxes."
			);
		}

		var now = timeProvider.GetUtcNow();
		var created = addresses.CreateMailbox(ownerUserId, normalized, provider, now);

		// SelfHosted owns the ingestion mailbox outright, so there is no
		// forwarding hop to prove and nothing to wait for.
		if (deploymentOptions.Value.Mode == DeploymentMode.SelfHosted)
		{
			created.MarkConnected(now);
		}

		// A double submit passes the check above twice; the index keeps one.
		return await dbContext.AddOrGetExistingAsync(created, FindAsync, cancellationToken);
	}

	/// <summary>
	/// Whether <paramref name="address"/> can be connected: it already is
	/// one of the owner's mailboxes, or the plan has room for another.
	/// </summary>
	public async Task<bool> CanConnectAsync(
		Guid ownerUserId,
		string address,
		CancellationToken cancellationToken = default
	)
	{
		var normalized = EmailAddress.Canonical(address);
		return await dbContext.ConnectedMailboxes.AnyAsync(
				mailbox => mailbox.OwnerUserId == ownerUserId && mailbox.Address == normalized,
				cancellationToken
			) || await plans.CanAddMailboxAsync(ownerUserId, cancellationToken);
	}

	/// <summary>Every mailbox the caller owns, oldest first.</summary>
	public async Task<IReadOnlyList<ConnectedMailbox>> ListAsync(
		Guid ownerUserId,
		CancellationToken cancellationToken = default
	)
	{
		return await dbContext
			.ConnectedMailboxes.Where(mailbox => mailbox.OwnerUserId == ownerUserId)
			.OrderBy(mailbox => mailbox.CreatedAt)
			.ThenBy(mailbox => mailbox.Id)
			.ToListAsync(cancellationToken);
	}

	public Task<ConnectedMailbox?> GetAsync(
		Guid ownerUserId,
		Guid id,
		CancellationToken cancellationToken = default
	) =>
		dbContext.ConnectedMailboxes.SingleOrDefaultAsync(
			mailbox => mailbox.Id == id && mailbox.OwnerUserId == ownerUserId,
			cancellationToken
		);
}
