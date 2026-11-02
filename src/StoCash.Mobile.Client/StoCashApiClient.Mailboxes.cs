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

	/// <summary>Takes a bank off its mailbox, with its templates.</summary>
	public Task DeleteSourceAsync(Guid id, CancellationToken cancellationToken = default) =>
		CommandAsync(HttpMethod.Delete, $"/notification-sources/{id}", null, cancellationToken);

	/// <summary>
	/// "I have imported the filter." Sends the probe that should come back
	/// through it; every call mints a fresh code, so this is also the retry.
	/// </summary>
	public Task<NotificationSourceResponse> SendProbeAsync(
		Guid id,
		CancellationToken cancellationToken = default
	) =>
		PostAsync(
			$"/notification-sources/{id}/send-probe",
			StoCashJsonContext.Default.NotificationSourceResponse,
			cancellationToken
		);
}
