using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace StoCash.Application.Tests;

/// <summary>
/// Linking a source to a payout account at creation. The account id arrives
/// from the caller, so the service is the place that has to prove the caller
/// owns it.
/// </summary>
public class NotificationSourceServiceAccountLinkTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeEmailSender _emailSender = new();
	private readonly NotificationSourceService _sut;

	public NotificationSourceServiceAccountLinkTests()
	{
		_sut = new NotificationSourceService(
			_database.Context,
			new FakeTimeProvider(Now),
			new VerificationProbeSender(_emailSender, NullLogger<VerificationProbeSender>.Instance),
			Options.Create(new DeploymentOptions { Mode = DeploymentMode.Cloud })
		);
	}

	private async Task<PayoutAccount> AddAccountAsync(Guid ownerUserId)
	{
		var account = PayoutAccount.Create(
			ownerUserId,
			"Conto principale",
			Now,
			iban: "IT60X0542811101000000123456",
			holderName: "M. Rossi"
		);

		_database.Context.PayoutAccounts.Add(account);
		await _database.Context.SaveChangesAsync();

		return account;
	}

	private Task<NotificationSource> CreateSourceAsync(Guid? payoutAccountId) =>
		_sut.CreateAsync(
			Owner,
			"Fineco",
			"@finecobank.com",
			FilterFormat.Manual,
			"user@gmail.com",
			payoutAccountId: payoutAccountId
		);

	[Fact]
	public async Task CreateAsync_LinksAnAccountTheCallerOwns()
	{
		var account = await AddAccountAsync(Owner);

		var source = await CreateSourceAsync(account.Id);

		var stored = await _database.Context.NotificationSources.FindAsync(source.Id);
		Assert.Equal(account.Id, stored!.PayoutAccountId);
	}

	/// <summary>
	/// Storing an id belonging to someone else would let one customer annotate
	/// another's account. The source is still created — the link is optional
	/// metadata, not a precondition — it just arrives unlinked.
	/// </summary>
	[Fact]
	public async Task CreateAsync_DropsAnAccountOwnedBySomeoneElse()
	{
		var foreignAccount = await AddAccountAsync(Guid.NewGuid());

		var source = await CreateSourceAsync(foreignAccount.Id);

		var stored = await _database.Context.NotificationSources.FindAsync(source.Id);
		Assert.NotNull(stored);
		Assert.Null(stored.PayoutAccountId);
	}

	[Fact]
	public async Task CreateAsync_DropsAnAccountThatDoesNotExist()
	{
		var source = await CreateSourceAsync(Guid.NewGuid());

		var stored = await _database.Context.NotificationSources.FindAsync(source.Id);
		Assert.Null(stored!.PayoutAccountId);
	}

	[Fact]
	public async Task CreateAsync_WithoutAnAccount_LeavesTheLinkNull()
	{
		var source = await CreateSourceAsync(null);

		var stored = await _database.Context.NotificationSources.FindAsync(source.Id);
		Assert.Null(stored!.PayoutAccountId);
	}

	public void Dispose() => _database.Dispose();
}
