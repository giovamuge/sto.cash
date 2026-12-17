using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StoCash.Application.Abstractions;
using StoCash.Application.Configuration;
using StoCash.Application.Identity;
using StoCash.Application.Security;
using StoCash.Domain.Banking;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Banking;

/// <summary>
/// Connecting a bank account as evidence: the owner consents on their bank's
/// own screen, the bank sends the browser back to the console with a code,
/// and the session it opens is stored encrypted, one row per account it
/// covers. Read-only by construction: <see cref="IBankFeed"/> cannot move money.
/// </summary>
public sealed partial class BankConnectionService(
	StoCashDbContext dbContext,
	IBankFeed feed,
	SecretProtector protector,
	TimeProvider timeProvider,
	IOptions<BankingOptions> options,
	IOptions<OAuthOptions> oauth
)
{
	/// <summary>A bank feed needs an Enable Banking application and the key that encrypts sessions.</summary>
	public bool IsAvailable => feed.IsConfigured && protector.IsConfigured;

	/// <summary>Registered with Enable Banking as the application's redirect URL: the console receives the browser.</summary>
	public string RedirectUrl =>
		$"{oauth.Value.RedirectBaseUrl.TrimEnd('/')}/accounts/bank/callback";

	public Task<IReadOnlyList<BankInstitution>> ListInstitutionsAsync(
		string country,
		CancellationToken cancellationToken = default
	) =>
		IsAvailable
			? feed.ListInstitutionsAsync(country.Trim().ToUpperInvariant(), cancellationToken)
			: Task.FromResult<IReadOnlyList<BankInstitution>>([]);

	/// <returns>The bank's consent screen; null when unavailable or the bank is not one Enable Banking lists.</returns>
	public async Task<string?> StartAsync(
		Guid ownerUserId,
		string institution,
		string country,
		string? returnUrl,
		CancellationToken cancellationToken = default
	)
	{
		if (!IsAvailable)
		{
			return null;
		}

		var banks = await ListInstitutionsAsync(country, cancellationToken);
		var bank = banks.FirstOrDefault(candidate =>
			string.Equals(candidate.Name, institution.Trim(), StringComparison.OrdinalIgnoreCase)
		);
		if (bank is null)
		{
			return null;
		}

		var now = timeProvider.GetUtcNow();
		var days = Math.Min(options.Value.ConsentDays, bank.MaxConsentDays ?? int.MaxValue);
		var (authorization, state) = BankAuthorization.Issue(
			ownerUserId,
			OAuthFlowService.SafeReturnUrl(returnUrl),
			now,
			options.Value.AuthorizationLifetime
		);
		dbContext.BankAuthorizations.Add(authorization);
		await dbContext.SaveChangesAsync(cancellationToken);

		return await feed.StartConsentAsync(
			bank,
			now.AddDays(days),
			RedirectUrl,
			state,
			cancellationToken
		);
	}

	/// <summary>The owner's connected accounts first, then the ones that were, newest first.</summary>
	public async Task<IReadOnlyList<BankConnection>> ListAsync(
		Guid ownerUserId,
		CancellationToken cancellationToken = default
	) =>
		await dbContext
			.BankConnections.AsNoTracking()
			.Where(connection => connection.OwnerUserId == ownerUserId)
			.OrderBy(connection => connection.DisconnectedAt != null)
			.ThenByDescending(connection => connection.ConnectedAt)
			.ToListAsync(cancellationToken);
}
