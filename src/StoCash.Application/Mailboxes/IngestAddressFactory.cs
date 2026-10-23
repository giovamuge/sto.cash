using System.Text;
using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Domain.Mailboxes;
using StoCash.Domain.Notifications;

namespace StoCash.Application.Mailboxes;

/// <summary>
/// Holds the deployment's ingest domain and server key so the rest of the
/// application can derive and resolve addresses without handling either.
///
/// A singleton, because the key is decoded once rather than on every inbound
/// message, and because there is exactly one of each per deployment.
/// </summary>
public sealed class IngestAddressFactory
{
	private readonly byte[] _serverKey;

	public IngestAddressFactory(IOptions<IngestOptions> options)
	{
		var settings = options.Value;
		Domain = settings.Domain.Trim();
		_serverKey = Encoding.UTF8.GetBytes(settings.ServerKey);
	}

	public string Domain { get; }

	/// <summary>
	/// Whether this deployment can issue ingest addresses at all. False is a
	/// legitimate state — a SelfHosted instance configures neither value — so
	/// callers check rather than catch.
	/// </summary>
	public bool IsConfigured => Domain.Length > 0 && _serverKey.Length > 0;

	public ConnectedMailbox CreateMailbox(
		Guid ownerUserId,
		string address,
		FilterFormat provider,
		DateTimeOffset now
	) =>
		// Without a key the address derived is meaningless, which is fine only
		// where nothing is attributed by address — SelfHosted. The Cloud path
		// refuses before it gets here (ConnectedMailboxService).
		ConnectedMailbox.Create(ownerUserId, address, provider, _serverKey, now);

	public string AddressFor(ConnectedMailbox mailbox) => mailbox.IngestAddressOn(Domain);

	public IngestAddressResolution Resolve(string? address) =>
		address is null ? IngestAddressResolution.Unknown : IngestAddress.Resolve(address, Domain);

	/// <summary>
	/// Fills in the local part of a mailbox created before one existed. See
	/// <see cref="ConnectedMailbox.TryDeriveIngestLocalPart"/>.
	/// </summary>
	public bool TryBackfill(ConnectedMailbox mailbox) =>
		mailbox.TryDeriveIngestLocalPart(RequireKey());

	private ReadOnlySpan<byte> RequireKey()
	{
		if (_serverKey.Length == 0)
		{
			throw new InvalidOperationException(
				"Ingest__ServerKey is not configured; a Cloud deployment cannot issue "
					+ "ingest addresses without it."
			);
		}

		return _serverKey;
	}
}
