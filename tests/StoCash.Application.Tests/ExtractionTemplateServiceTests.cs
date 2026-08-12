namespace StoCash.Application.Tests;

public class ExtractionTemplateServiceTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _timeProvider = new(
		new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
	);
	private readonly ExtractionTemplateService _sut;

	public ExtractionTemplateServiceTests()
	{
		_sut = new ExtractionTemplateService(_database.Context, _timeProvider);
	}

	private NotificationSource CreateAndPersistSource()
	{
		var source = NotificationSource.Create(
			Owner,
			"Fineco",
			"@finecobank.com",
			FilterFormat.Manual,
			"user@example.com",
			"VRFYX7K29Q4M",
			_timeProvider.GetUtcNow()
		);
		_database.Context.NotificationSources.Add(source);
		_database.Context.SaveChanges();
		return source;
	}

	[Fact]
	public async Task CreateAsync_PersistsTemplate()
	{
		var source = CreateAndPersistSource();

		var template = await _sut.CreateAsync(
			Owner,
			source.Id,
			"Bonifico istantaneo",
			"Importo: {{amount}}"
		);

		Assert.NotNull(template);
		var stored = await _database.Context.ExtractionTemplates.FindAsync(template.Id);
		Assert.NotNull(stored);
		Assert.Equal(source.Id, stored.NotificationSourceId);
		Assert.Equal("Bonifico istantaneo", stored.Name);
		Assert.Equal("Importo: {{amount}}", stored.BodyText);
	}

	[Fact]
	public async Task CreateAsync_ReturnsNull_ForUnknownSource()
	{
		var template = await _sut.CreateAsync(
			Owner,
			Guid.NewGuid(),
			"Bonifico",
			"Importo: {{amount}}"
		);

		Assert.Null(template);
	}

	[Fact]
	public async Task CreateAsync_PropagatesCompilerValidationError_ForMalformedTemplate()
	{
		var source = CreateAndPersistSource();

		await Assert.ThrowsAsync<ArgumentException>(() =>
			_sut.CreateAsync(Owner, source.Id, "Bonifico", "No placeholders here.")
		);
	}

	[Fact]
	public async Task CreateAsync_PropagatesCompilerValidationError_ForUnrecognizedPlaceholder()
	{
		var source = CreateAndPersistSource();

		await Assert.ThrowsAsync<ArgumentException>(() =>
			_sut.CreateAsync(Owner, source.Id, "Bonifico", "Nome: {{name}}")
		);
	}

	[Fact]
	public async Task ListAsync_ReturnsSourceTemplates_OrderedByCreatedAt()
	{
		var source = CreateAndPersistSource();
		var first = await _sut.CreateAsync(
			Owner,
			source.Id,
			"Bonifico istantaneo",
			"Importo: {{amount}}"
		);
		_timeProvider.Advance(TimeSpan.FromMinutes(1));
		var second = await _sut.CreateAsync(
			Owner,
			source.Id,
			"Bonifico SEPA",
			"Totale: {{amount}}"
		);

		var templates = await _sut.ListAsync(Owner, source.Id);

		Assert.Equal([first!.Id, second!.Id], templates.Select(t => t.Id));
	}

	[Fact]
	public async Task ListAsync_ReturnsEmpty_WhenSourceHasNoTemplates()
	{
		var source = CreateAndPersistSource();

		var templates = await _sut.ListAsync(Owner, source.Id);

		Assert.Empty(templates);
	}

	[Fact]
	public async Task DeleteAsync_RemovesTemplate()
	{
		var source = CreateAndPersistSource();
		var template = await _sut.CreateAsync(
			Owner,
			source.Id,
			"Bonifico istantaneo",
			"Importo: {{amount}}"
		);

		var deleted = await _sut.DeleteAsync(Owner, template!.Id);

		Assert.True(deleted);
		Assert.Empty(await _sut.ListAsync(Owner, source.Id));
	}

	[Fact]
	public async Task DeleteAsync_ReturnsFalse_ForUnknownId()
	{
		var deleted = await _sut.DeleteAsync(Owner, Guid.NewGuid());

		Assert.False(deleted);
	}

	public void Dispose() => _database.Dispose();
}
