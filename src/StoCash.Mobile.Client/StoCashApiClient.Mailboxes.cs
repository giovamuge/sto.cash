using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Json;

namespace StoCash.Mobile.Client;

/// <summary>
/// Connected mailboxes: forwarding with a filter, or a direct connection
/// granted on Google's consent screen. No password is ever sent.
/// </summary>
public sealed partial class StoCashApiClient
{
	public Task<IReadOnlyList<ConnectedMailboxResponse>> ListMailboxesAsync(
		CancellationToken cancellationToken = default
	) =>
		GetAsync(
			"/connected-mailboxes",
			StoCashJsonContext.Default.IReadOnlyListConnectedMailboxResponse,
			cancellationToken
		);

	public Task<ConnectedMailboxResponse> GetMailboxAsync(
		Guid id,
		CancellationToken cancellationToken = default
	) =>
		GetAsync(
			$"/connected-mailboxes/{id}",
			StoCashJsonContext.Default.ConnectedMailboxResponse,
			cancellationToken
		);

	/// <summary>What reached the mailbox's ingest address, newest first.</summary>
	public Task<IReadOnlyList<InboxEntryResponse>> GetMailboxInboxAsync(
		Guid id,
		CancellationToken cancellationToken = default
	) =>
		GetAsync(
			$"/connected-mailboxes/{id}/inbox",
			StoCashJsonContext.Default.IReadOnlyListInboxEntryResponse,
			cancellationToken
		);

	/// <summary>
	/// One page of every mailbox's inbox together, newest first. The next page
	/// starts at <see cref="InboxPage.Next"/>, which is handed back untouched.
	/// </summary>
	public async Task<InboxPage> ListInboxAsync(
		string? cursor = null,
		int limit = 50,
		CancellationToken cancellationToken = default
	)
	{
		var path = $"/connected-mailboxes/inbox?limit={limit}";
		if (cursor is not null)
		{
			path += $"&cursor={Uri.EscapeDataString(cursor)}";
		}

		using var response = await SendAsync(HttpMethod.Get, path, null, true, cancellationToken)
			.ConfigureAwait(false);
		var next = response.Headers.TryGetValues("X-Next-Cursor", out var values)
			? values.FirstOrDefault()
			: null;
		var entries = await ReadAsync(
				response,
				StoCashJsonContext.Default.IReadOnlyListInboxEntryResponse,
				cancellationToken
			)
			.ConfigureAwait(false);
		return new InboxPage(entries, next);
	}

	/// <summary>Idempotent per address: a second bank reuses the verified mailbox.</summary>
	public Task<ConnectedMailboxResponse> ConnectMailboxAsync(
		CreateConnectedMailboxRequest request,
		CancellationToken cancellationToken = default
	) =>
		WriteAsync(
			HttpMethod.Post,
			"/connected-mailboxes",
			request,
			StoCashJsonContext.Default.CreateConnectedMailboxRequest,
			StoCashJsonContext.Default.ConnectedMailboxResponse,
			cancellationToken
		);

	/// <summary>
	/// Google's consent page for read-only Gmail access, to open in the
	/// system browser. No password is ever sent from the phone.
	/// </summary>
	public Task<GmailAuthorizeResponse> AuthorizeGmailAsync(
		GmailAuthorizeRequest request,
		CancellationToken cancellationToken = default
	) =>
		WriteAsync(
			HttpMethod.Post,
			"/connected-mailboxes/gmail/authorize",
			request,
			StoCashJsonContext.Default.GmailAuthorizeRequest,
			StoCashJsonContext.Default.GmailAuthorizeResponse,
			cancellationToken
		);

	public Task<DirectMailboxStatusResponse> GetDirectStatusAsync(
		Guid id,
		CancellationToken cancellationToken = default
	) =>
		GetAsync(
			$"/connected-mailboxes/{id}/direct",
			StoCashJsonContext.Default.DirectMailboxStatusResponse,
			cancellationToken
		);

	public Task DisconnectDirectAsync(Guid id, CancellationToken cancellationToken = default) =>
		CommandAsync(
			HttpMethod.Delete,
			$"/connected-mailboxes/{id}/direct",
			null,
			cancellationToken
		);

	/// <summary>
	/// One rule for every bank on the mailbox, as text. Null while the
	/// mailbox has no bank (409) or cannot be read.
	/// </summary>
	public async Task<string?> GetMailboxFilterAsync(
		Guid id,
		CancellationToken cancellationToken = default
	)
	{
		var response = await SendAsync(
				HttpMethod.Get,
				$"/connected-mailboxes/{id}/filter",
				null,
				true,
				cancellationToken
			)
			.ConfigureAwait(false);

		using (response)
		{
			return response.IsSuccessStatusCode
				? await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false)
				: null;
		}
	}

	/// <summary>
	/// Removes a forwarding mailbox with its banks and inbox; payments stay.
	/// The owner's own forwarding and filter are theirs to delete.
	/// </summary>
	public Task DeleteMailboxAsync(Guid id, CancellationToken cancellationToken = default) =>
		CommandAsync(HttpMethod.Delete, $"/connected-mailboxes/{id}", null, cancellationToken);

	/// <summary>Takes a bank sender no account uses off its mailbox, with its templates.</summary>
	public Task DeleteSourceAsync(Guid id, CancellationToken cancellationToken = default) =>
		CommandAsync(HttpMethod.Delete, $"/notification-sources/{id}", null, cancellationToken);

	/// <summary>
	/// "My filter is in place." Mails the probe that must come back through
	/// the owner's own filter; every call mints a fresh code, so this is also
	/// the retry.
	/// </summary>
	public Task<ConnectedMailboxResponse> SendMailboxProbeAsync(
		Guid id,
		CancellationToken cancellationToken = default
	) =>
		PostAsync(
			$"/connected-mailboxes/{id}/send-probe",
			StoCashJsonContext.Default.ConnectedMailboxResponse,
			cancellationToken
		);

	/// <summary>The words the owner's filter looks for, which every probe carries.</summary>
	public Task<ConnectedMailboxResponse> SetProbeKeywordsAsync(
		Guid id,
		IReadOnlyList<string> keywords,
		CancellationToken cancellationToken = default
	) =>
		WriteAsync(
			HttpMethod.Put,
			$"/connected-mailboxes/{id}/probe-keywords",
			new ProbeKeywordsRequest(keywords),
			StoCashJsonContext.Default.ProbeKeywordsRequest,
			StoCashJsonContext.Default.ConnectedMailboxResponse,
			cancellationToken
		);
}
