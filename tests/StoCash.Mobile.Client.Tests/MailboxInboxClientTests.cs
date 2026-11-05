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

	[Fact]
	public async Task Reads_the_unified_inbox_a_page_at_a_time_following_the_cursor()
	{
		var mailbox = Guid.NewGuid();
		var handler = new StubHttp(
			HttpStatusCode.OK,
			$$"""
			[{"id":"6f2b8e2c-1c1a-4b5e-9a49-0b6f1e2d3c4a","connectedMailboxId":"{{mailbox}}",
			  "from":"notifiche@bank.example","subject":"Bonifico",
			  "receivedAt":"2026-10-28T09:00:00+00:00","kind":"Notification",
			  "outcome":null,"paymentId":null,"body":null}]
			""",
			("X-Next-Cursor", "abc_-")
		);

		var page = await StubHttp.Client(handler).ListInboxAsync("a+b", 10);

		Assert.Equal("/connected-mailboxes/inbox", handler.LastRequest!.RequestUri!.AbsolutePath);
		Assert.Equal("?limit=10&cursor=a%2Bb", handler.LastRequest.RequestUri.Query);
		Assert.Equal(mailbox, Assert.Single(page.Entries).ConnectedMailboxId);
		Assert.Equal("abc_-", page.Next);
	}

	[Fact]
	public async Task The_last_page_has_no_next_cursor()
	{
		var handler = new StubHttp(HttpStatusCode.OK, "[]");

		var page = await StubHttp.Client(handler).ListInboxAsync();

		Assert.Empty(page.Entries);
		Assert.Null(page.Next);
	}

	[Fact]
	public async Task Reads_the_summary_counts()
	{
		var handler = new StubHttp(
			HttpStatusCode.OK,
			"""
			{"payments":3,"paymentsByStatus":{"Pending":1,"NeedsReview":2},
			 "needingReview":2,"payoutAccounts":1,"connectedMailboxes":1}
			"""
		);

		var summary = await StubHttp.Client(handler).GetSummaryAsync();

		Assert.Equal("/me/summary", handler.LastRequest!.RequestUri!.AbsolutePath);
		Assert.Equal(2, summary.NeedingReview);
		Assert.Equal(3, summary.Payments);
	}
}
