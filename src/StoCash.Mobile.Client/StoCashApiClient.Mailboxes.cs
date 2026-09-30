using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Json;

namespace StoCash.Mobile.Client;

/// <summary>
/// Connected mailboxes: forwarding with a filter, or a direct connection with
/// an app password. The password goes out once, in a request body, and no
/// call here ever reads it back.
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

	public Task<MailProviderPresetResponse> GetDirectPresetAsync(
		string address,
		CancellationToken cancellationToken = default
	) =>
		GetAsync(
			$"/connected-mailboxes/direct/preset?address={Uri.EscapeDataString(address)}",
			StoCashJsonContext.Default.MailProviderPresetResponse,
			cancellationToken
		);

	/// <summary>
	/// Tests the login, then stores the password encrypted. Refusals carry
	/// "auth_failed", "host_required" or "unreachable" in <see cref="ApiException.Error"/>.
	/// </summary>
	public Task<ConnectedMailboxResponse> ConnectDirectAsync(
		ConnectDirectMailboxRequest request,
		CancellationToken cancellationToken = default
	) =>
		WriteAsync(
			HttpMethod.Post,
			"/connected-mailboxes/direct",
			request,
			StoCashJsonContext.Default.ConnectDirectMailboxRequest,
			StoCashJsonContext.Default.ConnectedMailboxResponse,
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
