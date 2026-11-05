namespace StoCash.Email.Tests;

/// <summary>
/// Which bank a message came from, as the owner sees it. The probe only proves
/// the filter's marker half, so the bank's own mail arriving is what proves the
/// sender half — and a sender nobody configured has to stand out, because that
/// is a filter catching the wrong mail.
/// </summary>
public class EmailIngestionPipelineArrivalTests : IDisposable
{
	private static readonly Guid Anna = Guid.NewGuid();

	private readonly IngestionPipelineFixture _fixture = new();

	[Fact]
	public async Task A_message_from_the_bank_names_its_source_and_marks_its_first_arrival()
	{
		var anna = await _fixture.ConnectAsync(Anna, "anna@gmail.com");

		// Unreadable still counts: the filter forwarded the bank's own mail.
		await _fixture.ProcessAsync(
			"Il tuo estratto conto è disponibile.",
			_fixture.IngestAddressOf(anna)
		);

		var source = await _fixture.SourceOfAsync(anna.Id);
		var entry = Assert.Single(await _fixture.InboxAsync(anna.Id));
		Assert.Equal(source.Id, entry.NotificationSourceId);
		Assert.NotNull(source.FirstNotificationAt);
	}

	[Fact]
	public async Task A_sender_the_owner_never_configured_is_shown_as_unrecognised()
	{
		var anna = await _fixture.ConnectAsync(Anna, "anna@gmail.com");

		await _fixture.ProcessMessageAsync(
			"newsletter@shop.example",
			"Saldi",
			"Importo: 10,00 EUR",
			_fixture.IngestAddressOf(anna)
		);

		var entry = Assert.Single(await _fixture.InboxAsync(anna.Id));
		Assert.Null(entry.NotificationSourceId);
		Assert.Null((await _fixture.SourceOfAsync(anna.Id)).FirstNotificationAt);
	}

	public void Dispose() => _fixture.Dispose();
}
