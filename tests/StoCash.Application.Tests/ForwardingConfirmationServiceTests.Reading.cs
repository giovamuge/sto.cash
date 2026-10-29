namespace StoCash.Application.Tests;

/// <summary>
/// What is read out of Google's message: the link always, the code when the
/// older format carries one.
/// </summary>
public partial class ForwardingConfirmationServiceTests
{
	[Fact]
	public async Task ReadsTheCodeFromTheSubjectAndTheLinkFromTheBody()
	{
		var mailbox = await AddMailboxAsync();

		var handled = await _sut.TryHandleAsync(
			Confirmation(
				"(#123456789) Gmail Forwarding Confirmation - Receive Mail from anna@gmail.com",
				"anna@gmail.com has requested to forward mail to you.\n"
					+ "https://mail-settings.google.com/mail/vf-ANGjdJ8-abc\n"
			),
			mailbox.Id
		);

		Assert.True(handled);

		var stored = await ReloadAsync(mailbox.Id);
		Assert.Equal("123456789", stored.ForwardingConfirmationCode);
		Assert.Equal(
			"https://mail-settings.google.com/mail/vf-ANGjdJ8-abc",
			stored.ForwardingConfirmationUrl
		);
		Assert.Equal(Now, stored.ForwardingConfirmationAt);
	}

	/// <summary>
	/// The message Google sends today, here in Italian: no code in the subject
	/// or the body, only the link — and a cancel link on the same host after
	/// it, which must not be the one offered.
	/// </summary>
	[Fact]
	public async Task RecordsTheLinkOfAConfirmationThatHasNoCode()
	{
		var mailbox = await AddMailboxAsync();

		var handled = await _sut.TryHandleAsync(
			Confirmation(
				"(Conferma inoltro Gmail - Posta ricevuta da anna@gmail.com)",
				"anna@gmail.com ha richiesto l'inoltro automatico della\n"
					+ "posta al tuo indirizzo email.\n\n"
					+ "fai clic sul link di seguito per confermare la richiesta:\n\n"
					+ "https://mail-settings.google.com/mail/vf-%5BCONFIRM%5D-abc\n\n"
					+ "fai clic su questo link per annullare la verifica:\n"
					+ "https://mail-settings.google.com/mail/uf-%5BCANCEL%5D-abc\n"
			),
			mailbox.Id
		);

		Assert.True(handled);

		var stored = await ReloadAsync(mailbox.Id);
		Assert.Null(stored.ForwardingConfirmationCode);
		Assert.Equal(
			"https://mail-settings.google.com/mail/vf-%5BCONFIRM%5D-abc",
			stored.ForwardingConfirmationUrl
		);
		Assert.Equal(Now, stored.ForwardingConfirmationAt);
	}

	/// <summary>
	/// The subject form is the reliable one, but a body label is the fallback
	/// when a locale or a client rewrites it away.
	/// </summary>
	[Fact]
	public async Task FallsBackToTheLabelledCodeInTheBody()
	{
		var mailbox = await AddMailboxAsync();

		await _sut.TryHandleAsync(
			Confirmation(
				"Gmail Forwarding Confirmation",
				"Confirmation code: 987654321\nPlease paste it into Gmail."
			),
			mailbox.Id
		);

		Assert.Equal("987654321", (await ReloadAsync(mailbox.Id)).ForwardingConfirmationCode);
	}
}
