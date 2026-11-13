using StoCash.Domain.Notifications;
using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>
/// The owner writes the rule in their own mail, by hand: forward to this
/// email's sto.cash address only the payment notifications, never to spam —
/// the console's filter step. Then the test goes out, built to pass the rule
/// they describe: a test from sto.cash never comes from the bank, so a filter
/// by words gets those words in the test, a filter by sender has to let the
/// marker through as well. A ready-made Gmail filter stays on offer, once
/// there are banks on the email to put in it.
/// </summary>
internal sealed partial class ConnectScreen
{
	/// <summary>The subject marker every probe carries.</summary>
	private const string ProbeMarker = "[StoCash-Verify]";

	private enum FilterMode
	{
		Keywords,
		Sender,
	}

	private FilterMode _filterMode = FilterMode.Keywords;
	private string? _keywords;

	private View FilterStep()
	{
		var mailbox = model.Mailbox!;
		var keywords = new Editor
		{
			AutoSize = EditorAutoSizeOption.TextChanges,
			MinimumHeightRequest = 88,
			Placeholder = Strings.Web("connect.filter.keywordsPlaceholder"),
			Text = _keywords ?? string.Join('\n', mailbox.ProbeKeywords),
		};
		keywords.TextChanged += (_, args) => _keywords = args.NewTextValue;

		var step = new VerticalStackLayout
		{
			Spacing = 24,
			Children =
			{
				Rows.Group(
					Strings.Web("connect.filter.parts.create"),
					model.Sources.Count > 0
						? Strings.Web(
							"connect.filter.manual.senders",
							(
								"senders",
								string.Join(
									", ",
									model.Sources.Select(source => source.SenderPattern)
								)
							)
						)
						: null,
					Instruction(1, Strings.Web("connect.filter.manual.create")),
					Copyable(
						$"2 · {Strings.Web("connect.filter.manual.forward")}",
						mailbox.IngestAddress ?? ""
					),
					Instruction(3, Strings.Web("connect.filter.manual.match")),
					Instruction(4, Strings.Web("connect.filter.manual.spam"))
				),
				Rows.RadioGroup<FilterMode>(
					Strings.Web("connect.filter.parts.test"),
					Strings.Web("connect.filter.parts.testHint"),
					[Option(FilterMode.Keywords, "keywords"), Option(FilterMode.Sender, "sender")],
					_filterMode,
					chosen =>
					{
						_filterMode = chosen;
						Render();
					}
				),
			},
		};

		// The ready-made filter belongs with the instructions it replaces.
		if (mailbox.Provider == FilterFormat.Gmail && model.Sources.Count > 0)
		{
			step.Children.Insert(
				1,
				Rows.Group(
					null,
					Strings.Get(Strings.ConnectDesktopOnly),
					Rows.Action(
						$"{Strings.Web("connect.filter.optionalDownload")} {Strings.Web("connect.filter.gmail.downloadButton")}",
						() => _ = ShareFilterAsync(mailbox.Id)
					)
				)
			);
		}

		step.Children.Add(
			_filterMode == FilterMode.Keywords
				? Forms.Stack(
					Forms.Labelled(Strings.Web("connect.filter.keywords"), Inputs.Frame(keywords)),
					Forms.Note(Strings.Web("connect.filter.keywordsHint"))
				)
				: Rows.Group(
					null,
					Strings.Web("connect.filter.markerHint"),
					Copyable(Strings.Web("connect.steps.verify.label"), ProbeMarker)
				)
		);

		step.Children.Add(
			Buttons.Cta(
				$"{Strings.Web("connect.filter.send")} →",
				new Command(async () =>
				{
					var byWords = _filterMode == FilterMode.Keywords;
					var phrases = byWords ? ProbeKeywords.Read(_keywords ?? keywords.Text) : [];
					if (ProbeKeywords.Check(phrases, required: byWords) is { } problem)
					{
						Render(
							problem == ProbeKeywordProblem.Required
								? "connect.filter.keywordsRequired"
								: "connect.filter.keywordsTooLong"
						);
						return;
					}

					await DoAsync(() => model.SendProbeAsync(phrases));
				})
			)
		);

		return step;
	}

	private static (FilterMode, string, string?) Option(FilterMode mode, string key) =>
		(
			mode,
			Strings.Web($"connect.filter.mode.{key}.name"),
			Strings.Web($"connect.filter.mode.{key}.hint")
		);
}
