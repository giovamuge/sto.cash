using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace StoCash.Application.Tests;

/// <summary>
/// The AddConnectedMailboxes migration builds one mailbox per distinct (owner,
/// address) pair but cannot derive its ingest address — the derivation is an
/// HMAC keyed on Ingest:ServerKey and SQL has neither. This is what finishes
/// the job, so these tests are about the half-migrated row it inherits.
/// </summary>
public class IngestAddressBackfillTests : IDisposable
{
	private readonly SqliteTestDatabase _database = new();

	private IngestAddressBackfill Backfill(IngestAddressFactory addresses) =>
		new(_database.Context, addresses, NullLogger<IngestAddressBackfill>.Instance);

	/// <summary>
	/// The migration leaves IngestLocalPart empty, which EF cannot produce
	/// through ConnectedMailbox.Create — so the row is written as raw SQL, the
	/// same way the migration writes it.
	/// </summary>
	private async Task<Guid> AddMigratedMailboxAsync()
	{
		var id = Guid.NewGuid();

		await _database.Context.Database.ExecuteSqlRawAsync(
			"""
			INSERT INTO ConnectedMailboxes
				(Id, OwnerUserId, Address, Provider, IngestLocalPart, State, CreatedAt, Method, ProbeKeywords)
			VALUES ({0}, {1}, 'user@gmail.com', 0, '', 0, '2026-01-01 00:00:00+00:00', 0, '');
			""",
			id.ToString().ToUpperInvariant(),
			Guid.NewGuid().ToString().ToUpperInvariant()
		);

		return id;
	}

	[Fact]
	public async Task RunAsync_DerivesTheAddressTheMigrationCouldNot()
	{
		var id = await AddMigratedMailboxAsync();

		await Backfill(TestMailboxes.Addresses).RunAsync();

		var mailbox = await _database.Context.ConnectedMailboxes.FindAsync(id);
		Assert.Equal(
			IngestAddress.LocalPartFor(id, "test-ingest-server-key"u8),
			mailbox!.IngestLocalPart
		);
	}

	/// <summary>
	/// It runs on every start, so a second pass must not rewrite an address an
	/// installed Gmail filter is already forwarding to.
	/// </summary>
	[Fact]
	public async Task RunAsync_IsIdempotent()
	{
		var id = await AddMigratedMailboxAsync();
		var backfill = Backfill(TestMailboxes.Addresses);

		await backfill.RunAsync();
		var derived = (await _database.Context.ConnectedMailboxes.FindAsync(id))!.IngestLocalPart;
		await backfill.RunAsync();

		var mailbox = await _database.Context.ConnectedMailboxes.FindAsync(id);
		Assert.Equal(derived, mailbox!.IngestLocalPart);
	}

	/// <summary>
	/// A SelfHosted instance configures no ingest domain or key and needs no
	/// addresses; the backfill must not throw its way through startup.
	/// </summary>
	[Fact]
	public async Task RunAsync_DoesNothingWhenIngestIsNotConfigured()
	{
		var id = await AddMigratedMailboxAsync();
		var unconfigured = new IngestAddressFactory(Options.Create(new IngestOptions()));

		await Backfill(unconfigured).RunAsync();

		var mailbox = await _database.Context.ConnectedMailboxes.FindAsync(id);
		Assert.Equal(string.Empty, mailbox!.IngestLocalPart);
	}

	public void Dispose() => _database.Dispose();
}
