namespace StoCash.Application.Tests;

/// <summary>
/// What one ingestion cycle loads once and reads for every message: read-only
/// rows, the sources grouped by mailbox, the templates compiled one time.
/// </summary>
public sealed class NotificationSourceScopeTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private readonly SqliteTestDatabase _database = new();

	[Fact]
	public async Task Loading_the_scope_tracks_nothing()
	{
		var mailbox = await TestMailboxes.AddAsync(_database.Context, Owner);
		var source = await AddSourceAsync(mailbox, "@fineco.example");
		await AddTemplateAsync(source, "Importo: {{amount}}", Now);
		_database.Context.ChangeTracker.Clear();

		await Resolver().LoadScopeAsync();

		Assert.Empty(_database.Context.ChangeTracker.Entries());
	}

	[Fact]
	public async Task A_message_sees_only_its_mailboxs_sources_and_the_same_list_each_time()
	{
		var anna = await TestMailboxes.AddAsync(_database.Context, Owner, "anna@gmail.com");
		var marco = await TestMailboxes.AddAsync(
			_database.Context,
			Guid.NewGuid(),
			"marco@gmail.com"
		);
		var annas = await AddSourceAsync(anna, "@fineco.example");
		await AddSourceAsync(marco, "@fineco.example");
		var scope = await Resolver().LoadScopeAsync();

		var first = scope.Attribute(TestMailboxes.Addresses.AddressFor(anna));
		var again = scope.Attribute(TestMailboxes.Addresses.AddressFor(anna));

		Assert.Equal([annas.Id], first.Sources.Select(source => source.Id));
		Assert.Same(first.Sources, again.Sources);
	}

	[Fact]
	public async Task A_sources_labels_pool_its_templates_oldest_first_then_its_own_and_are_compiled_once()
	{
		var mailbox = await TestMailboxes.AddAsync(_database.Context, Owner);
		var source = await AddSourceAsync(mailbox, "@fineco.example", amountLabel: "Totale:");
		await AddTemplateAsync(source, "Importo: {{amount}}", Now.AddMinutes(2));
		await AddTemplateAsync(
			source,
			"Accredito: {{amount}} Causale: {{token}}",
			Now.AddMinutes(1)
		);
		var scope = await Resolver().LoadScopeAsync();
		var loaded = Assert.Single(scope.AllSources);

		var match = scope.MatchFor(loaded);

		Assert.Equal(["Accredito:", "Importo:", "Totale:"], match.Labels.AmountLabels);
		Assert.Equal(["Causale:"], match.Labels.TokenLabels);
		Assert.Same(match, scope.MatchFor(loaded));
	}

	[Fact]
	public async Task A_message_from_no_source_is_read_with_no_labels()
	{
		await TestMailboxes.AddAsync(_database.Context, Owner);
		var scope = await Resolver().LoadScopeAsync();

		var match = scope.MatchFor(null);

		Assert.Null(match.Source);
		Assert.Empty(match.Labels.AmountLabels);
	}

	[Fact]
	public async Task The_first_arrival_of_a_source_is_recorded_once_per_cycle_and_never_again_once_stored()
	{
		var mailbox = await TestMailboxes.AddAsync(_database.Context, Owner);
		var fresh = await AddSourceAsync(mailbox, "@fresh.example");
		var known = await AddSourceAsync(mailbox, "@known.example");
		await new NotificationSourceVerificationService(
			_database.Context,
			new FakeTimeProvider(Now),
			Microsoft
				.Extensions
				.Logging
				.Abstractions
				.NullLogger<NotificationSourceVerificationService>
				.Instance
		).RecordArrivalAsync(known.Id);
		_database.Context.ChangeTracker.Clear();
		var scope = await Resolver().LoadScopeAsync();
		var freshInScope = scope.AllSources.Single(source => source.Id == fresh.Id);
		var knownInScope = scope.AllSources.Single(source => source.Id == known.Id);

		Assert.True(scope.ArrivalNeedsRecording(freshInScope));
		Assert.False(scope.ArrivalNeedsRecording(freshInScope));
		Assert.False(scope.ArrivalNeedsRecording(knownInScope));
	}

	private NotificationSourceResolver Resolver() =>
		new(_database.Context, TestMailboxes.Addresses, TestOptions.Deployment());

	private async Task<NotificationSource> AddSourceAsync(
		ConnectedMailbox mailbox,
		string sender,
		string? amountLabel = null
	)
	{
		var source = NotificationSource.Create(
			mailbox.OwnerUserId,
			mailbox.Id,
			"Bank",
			sender,
			FilterFormat.Manual,
			Now,
			amountLabel: amountLabel
		);
		_database.Context.NotificationSources.Add(source);
		await _database.Context.SaveChangesAsync();
		return source;
	}

	private async Task AddTemplateAsync(NotificationSource source, string body, DateTimeOffset at)
	{
		_database.Context.ExtractionTemplates.Add(
			ExtractionTemplate.Create(source.Id, "t", body, at)
		);
		await _database.Context.SaveChangesAsync();
	}

	public void Dispose() => _database.Dispose();
}
