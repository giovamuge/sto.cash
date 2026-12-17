using StoCash.Application.Abstractions;
using StoCash.Application.Banking;

namespace StoCash.TestSupport;

/// <summary>Enable Banking, scripted: what it answers, and what it was asked.</summary>
public sealed class FakeBankFeed : IBankFeed
{
	public static readonly BankInstitution Intesa = new("Intesa Sanpaolo", "IT", 180);

	public bool IsConfigured { get; set; } = true;

	public List<BankInstitution> Institutions { get; } = [Intesa];

	public string? LastState { get; private set; }

	public DateTimeOffset? LastValidUntil { get; private set; }

	/// <summary>What the next code opens; null is the bank refusing it.</summary>
	public BankSession? Session { get; set; } =
		new(
			"session-1",
			Intesa,
			new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero),
			[new BankAccount("uid-1", "IT60X0542811101000000123456", "Conto", "EUR")]
		);

	/// <summary>What a read of each account returns; a missing account reads empty.</summary>
	public Dictionary<string, BankRead> Reads { get; } = [];

	/// <summary>Accounts whose read fails as a network error would.</summary>
	public HashSet<string> Failing { get; } = [];

	public List<(string Uid, DateOnly From)> ReadsAsked { get; } = [];

	public List<string> Closed { get; } = [];

	public Task<IReadOnlyList<BankInstitution>> ListInstitutionsAsync(
		string country,
		CancellationToken cancellationToken = default
	) =>
		Task.FromResult<IReadOnlyList<BankInstitution>>(
			Institutions.Where(bank => bank.Country == country).ToList()
		);

	public Task<string> StartConsentAsync(
		BankInstitution institution,
		DateTimeOffset validUntil,
		string redirectUrl,
		string state,
		CancellationToken cancellationToken = default
	)
	{
		LastState = state;
		LastValidUntil = validUntil;
		return Task.FromResult($"https://bank.test/consent?state={state}");
	}

	public Task<BankSession?> OpenSessionAsync(
		string code,
		CancellationToken cancellationToken = default
	) => Task.FromResult(Session);

	public Task<BankRead> ReadCreditsAsync(
		string accountUid,
		DateOnly from,
		CancellationToken cancellationToken = default
	)
	{
		ReadsAsked.Add((accountUid, from));
		if (Failing.Contains(accountUid))
		{
			throw new HttpRequestException("bank down");
		}

		return Task.FromResult(Reads.GetValueOrDefault(accountUid) ?? new BankRead([], false));
	}

	public Task CloseSessionAsync(string sessionId, CancellationToken cancellationToken = default)
	{
		Closed.Add(sessionId);
		return Task.CompletedTask;
	}
}
