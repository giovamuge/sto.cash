using System.Globalization;
using StoCash.Domain.Mailboxes;
using StoCash.Mobile.Client.Contracts;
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
	/// <summary>Reconciliation outcomes, grouped into what the owner needs to know.</summary>
	private static readonly Dictionary<string, string> Outcome = new(StringComparer.Ordinal)
	{
		["Matched"] = "settled",
		["AlreadyPaid"] = "settled",
		["ReviewRequired"] = "review",
		["Ambiguous"] = "review",
		["NotATransaction"] = "notATransaction",
	};

	public static View Build(
		IReadOnlyList<InboxEntryResponse> entries,
		string? ingestAddress,
		string? confirmationUrl,
		Func<Guid, Task> openPayment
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
			rows.Add(Entry(entry, openPayment));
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

	private static View Entry(InboxEntryResponse entry, Func<Guid, Task> openPayment)
	{
		var verdict =
			entry.Kind == InboxEntryKind.Notification
				? Outcome.GetValueOrDefault(entry.Outcome ?? string.Empty, "unmatched")
				: null;
		var (label, color) = verdict switch
		{
			"settled" => (Strings.Web("inbox.outcome.settled"), Theme.Role.Success),
			"review" => (Strings.Web("inbox.outcome.review"), Theme.Role.Danger),
			{ } other => (Strings.Web($"inbox.outcome.{other}"), Theme.Role.Tertiary),
			null => (Strings.Web($"inbox.kind.{entry.Kind}"), Theme.Role.Warning),
		};

		return Rows.Row(
			entry.Subject ?? Strings.Web("inbox.noSubject"),
			$"{entry.From} · {entry.ReceivedAt.ToLocalTime().ToString("g", CultureInfo.CurrentCulture)}",
			trailing: Pills.Badge(label, color),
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
