using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;

namespace StoCash.Mobile.Views;

/// <summary>
/// The parts every form here is made of, so a new screen is a list of fields
/// rather than a re-derivation of the spacing.
///
/// A form is one <see cref="Grid"/>. The obvious way to write this — a
/// vertical stack of per-field stacks, each holding a label above its input —
/// is the exact shape .NET MAUI's performance guidance names as wasteful:
/// "don't attempt to reproduce the appearance of a specific layout by using
/// combinations of other layouts, as this results in unnecessary layout
/// calculations being performed". A five-field form built that way is six
/// layout containers measuring and arranging each other; built as one grid
/// with a row per line, it is one.
/// </summary>
internal static partial class Forms
{
	internal const double Gutter = 24;

	/// <summary>Space between a label and the input it names.</summary>
	private const double LabelGap = 8;

	/// <summary>Space above a field's label: a new subject.</summary>
	private const double SubjectGap = 22;

	/// <summary>A hint or status under the field it explains.</summary>
	private const double HintGap = 6;

	/// <summary>Above a filled button: text and the action it leads to are apart.</summary>
	private const double ActionGap = 28;

	/// <summary>
	/// A line of a form: either a labelled input, or a bare view that stands on
	/// its own (a heading, an error, a button).
	///
	/// The implicit conversion is what lets a screen list both kinds in one
	/// call without wrapping the plain ones, so flattening the layout did not
	/// cost the call sites their readability.
	/// </summary>
	internal readonly struct Field(string? label, View content)
	{
		internal string? Label { get; } = label;

		internal View Content { get; } = content;

		public static implicit operator Field(View content) => new(null, content);
	}

	internal static Field Labelled(string label, View field) => new(label, field);

	/// <summary>
	/// Every line of the form as a row of a single grid: a labelled field
	/// contributes two rows, a bare view one. Gaps are margins on the content
	/// rather than empty views between rows, since a spacer is an element the
	/// layout pass measures and arranges in order to draw nothing.
	/// </summary>
	internal static ScrollView Page(params Field[] fields) =>
		new() { Padding = new Thickness(Gutter, 20), Content = Stack(fields) };

	/// <summary>The same form without its own scroll view, for a screen that already scrolls.</summary>
	internal static Grid Stack(params Field[] fields)
	{
		var grid = new Grid { RowSpacing = 0 };

		foreach (var field in fields)
		{
			var first = grid.RowDefinitions.Count == 0;
			if (field.Label is { } label)
			{
				var heading = Surfaces.MicroLabel(label);
				Space(heading, first ? 0 : SubjectGap, 0);
				Place(grid, heading);
				Space(field.Content, LabelGap, 0);
			}
			else if (!first)
			{
				Space(field.Content, GapAbove(field.Content), 0);
			}

			Place(grid, field.Content);
		}

		return grid;
	}

	/// <summary>
	/// The one rule for vertical rhythm, by what the line is: a hint sits close
	/// under its field, a text button closer still, a filled button well apart
	/// from the text above it, anything else as a new subject.
	/// </summary>
	private static double GapAbove(View view) =>
		view switch
		{
			Button { BackgroundColor: { Alpha: 0 } } => 2,
			Button => ActionGap,
			Label => HintGap,
			_ => SubjectGap,
		};

	/// <summary>Appends a row sized to its content and puts the view in it.</summary>
	private static void Place(Grid grid, View child)
	{
		grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
		grid.Add(child);
		Grid.SetRow((BindableObject)child, grid.RowDefinitions.Count - 1);
	}

	/// <summary>
	/// Adds to whatever margin the view already carries instead of replacing
	/// it, so a view that arrives with spacing of its own keeps it.
	/// </summary>
	private static void Space(View view, double top, double bottom)
	{
		var margin = view.Margin;
		view.Margin = new Thickness(
			margin.Left,
			margin.Top + top,
			margin.Right,
			margin.Bottom + bottom
		);
	}
}
