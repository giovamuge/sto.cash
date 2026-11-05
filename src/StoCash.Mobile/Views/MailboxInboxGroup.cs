using System.Globalization;
using StoCash.Domain.Mailboxes;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>
/// The owner's sto.cash inbox — the console's MailboxInbox: what reached the
/// mailbox's ingest address and what became of it. Google's confirmation can
/// be opened from here, the forwarding test shows up the moment it arrives,
/// and a notification leads to the payment it settled.
///
/// A body is untrusted plain text (its From header can be forged): it is shown
/// as text, folded away, and the one link offered is the mailbox's own
/// confirmation URL, which the API accepts only on Google's domains.
/// </summary>
internal static class MailboxInboxGroup
{
	/// <param name="senders">
	/// The bank senders on this mailbox, to flag a bank notice from none of
	/// them. Null when the screen does not know them all: nothing is flagged.
	/// </param>
	public static View Build(
		IReadOnlyList<InboxEntryResponse> entries,
		string? ingestAddress,
		string? confirmationUrl,
		Func<Guid, Task> openPayment,
		IReadOnlyList<string>? senders = null
	)
	{
		var rows = new List<View?>();
		if (entries.Count == 0)
		{
			rows.Add(
				Rows.Row(
					ingestAddress is null
						? Strings.Web("inbox.emptyNoAddress")
						: Strings.Web("inbox.empty", ("address", ingestAddress)),
					chevron: false
				)
			);
		}

		foreach (var entry in entries)
		{
			rows.Add(Entry(entry, openPayment, senders));
			if (entry.Kind != InboxEntryKind.ProviderMessage)
			{
				continue;
			}

			if (confirmationUrl is not null)
			{
				rows.Add(
					Rows.Action(
						Strings.Web("inbox.openConfirmation"),
						() => _ = Launcher.Default.OpenAsync(confirmationUrl)
					)
				);
			}
			if (entry.Body is { } body)
			{
				rows.Add(Body(body));
			}
		}

		return Rows.Group(Strings.Web("inbox.title"), Strings.Web("inbox.privacy"), [.. rows]);
	}

	private static View Entry(
		InboxEntryResponse entry,
		Func<Guid, Task> openPayment,
		IReadOnlyList<string>? senders
	)
	{
		var (label, color) = InboxRules.VerdictOf(entry.Kind, entry.Outcome) switch
		{
			InboxVerdict.Settled => (Strings.Web("inbox.outcome.settled"), Theme.Role.Success),
			InboxVerdict.Review => (Strings.Web("inbox.outcome.review"), Theme.Role.Danger),
			{ } other => (Strings.Web($"inbox.outcome.{other.Key()}"), Theme.Role.Tertiary),
			null => (Strings.Web($"inbox.kind.{entry.Kind}"), Theme.Role.Warning),
		};

		// A bank notice from a sender none of this mailbox's banks writes from:
		// a filter catching the wrong mail, which the inbox is where to see.
		var unknown = senders is not null && InboxRules.IsUnrecognised(entry, senders);

		return Rows.Row(
			entry.Subject ?? Strings.Web("inbox.noSubject"),
			$"{entry.From} · {entry.ReceivedAt.ToLocalTime().ToString("g", CultureInfo.CurrentCulture)}",
			trailing: unknown
				? new HorizontalStackLayout
				{
					Spacing = 6,
					Children =
					{
						Pills.Badge(Strings.Web("inbox.unknownSender"), Theme.Role.Danger),
						Pills.Badge(label, color),
					},
				}
				: Pills.Badge(label, color),
			tapped: entry.PaymentId is { } id ? () => _ = openPayment(id) : null,
			chevron: entry.PaymentId is not null
		);
	}

	/// <summary>Folded until asked for: it is the provider's text, not ours.</summary>
	private static View Body(string body)
	{
		var text = new VerticalStackLayout
		{
			Spacing = 6,
			IsVisible = false,
			Padding = new Thickness(16, 0, 16, 12),
			Children =
			{
				Typography.Caption(Strings.Web("inbox.untrusted"), Theme.Role.Tertiary),
				Typography.Footnote(body, Theme.Role.Secondary),
			},
		};

		return new VerticalStackLayout
		{
			Children =
			{
				Rows.Action(
					Strings.Web("inbox.readMessage"),
					() => text.IsVisible = !text.IsVisible
				),
				text,
			},
		};
	}
}
