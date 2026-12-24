using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Application.Mailboxes;
using StoCash.Application.NotificationSources;
using StoCash.Domain.Mailboxes;
using StoCash.Domain.Notifications;

namespace StoCash.TestSupport;

/// <summary>
/// Connected mailboxes for tests that need one but are not about one.
///
/// Almost every notification-source test now needs a mailbox to hang a source
/// off, and building one by hand means repeating the ingest key in a dozen
/// files — where the one thing that must not drift is which key derived which
/// address.
/// </summary>
public static class TestMailboxes
{
	public static IngestAddressFactory Addresses { get; } = new(TestOptions.Ingest());

	public static ConnectedMailboxService Service(
		StoCashDbContext dbContext,
		TimeProvider timeProvider,
		DeploymentMode mode = DeploymentMode.Cloud,
		FakeEmailSender? emailSender = null
	) =>
		new(
			dbContext,
			Addresses,
			timeProvider,
			new VerificationProbeSender(
				emailSender ?? new FakeEmailSender(),
				NullLogger<VerificationProbeSender>.Instance
			),
			Options.Create(new DeploymentOptions { Mode = mode }),
			TestPlans.Service(dbContext, timeProvider, mode)
		);

	/// <summary>Persists a Pending mailbox and returns it.</summary>
	public static async Task<ConnectedMailbox> AddAsync(
		StoCashDbContext dbContext,
		Guid ownerUserId,
		string address = "user@gmail.com",
		FilterFormat provider = FilterFormat.Gmail,
		DateTimeOffset? createdAt = null
	)
	{
		var mailbox = Addresses.CreateMailbox(
			ownerUserId,
			address,
			provider,
			createdAt ?? new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
		);

		dbContext.ConnectedMailboxes.Add(mailbox);
		await dbContext.SaveChangesAsync();

		return mailbox;
	}
}
