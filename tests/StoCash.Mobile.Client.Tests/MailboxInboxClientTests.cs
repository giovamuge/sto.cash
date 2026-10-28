using System.Net;
using StoCash.Domain.Mailboxes;

namespace StoCash.Mobile.Client.Tests;

/// <summary>The sto.cash inbox as the phone reads it.</summary>
public class MailboxInboxClientTests
{
	[Fact]
	public async Task Reads_the_inbox_with_its_kinds_and_only_the_providers_body()
	{
		var mailbox = Guid.NewGuid();
		var handler = new StubHttp(
			HttpStatusCode.OK,
			"""
			[
			  {"id":"6f2b8e2c-1c1a-4b5e-9a49-0b6f1e2d3c4a","from":"notifiche@bank.example",
			   "subject":"Bonifico","receivedAt":"2026-10-28T09:00:00+00:00",
			   "kind":"Notification","outcome":"Matched",
			   "paymentId":"9a1e7c3d-2b4f-4c6a-8e5d-1f2a3b4c5d6e","body":null},
			  {"id":"1c2d3e4f-5a6b-4c7d-8e9f-0a1b2c3d4e5f","from":"forwarding-noreply@google.com",
			   "subject":"(#123456789) Gmail Forwarding Confirmation",
			   "receivedAt":"2026-10-28T08:00:00+00:00","kind":"ProviderMessage",
			   "outcome":null,"paymentId":null,"body":"Confirmation code: 123456789"}
			]
			"""
		);

		var inbox = await StubHttp.Client(handler).GetMailboxInboxAsync(mailbox);

		Assert.EndsWith(
			$"/connected-mailboxes/{mailbox}/inbox",
			handler.LastRequest!.RequestUri!.AbsolutePath
		);
		Assert.Equal(
			[InboxEntryKind.Notification, InboxEntryKind.ProviderMessage],
			inbox.Select(e => e.Kind)
		);
		Assert.Null(inbox[0].Body);
		Assert.Equal("Confirmation code: 123456789", inbox[1].Body);
	}
}
