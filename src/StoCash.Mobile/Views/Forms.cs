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
internal static class Forms
{
	internal const double Gutter = 24;

	/// <summary>Space between a label and the input it names.</summary>
	private const double LabelGap = 8;

	/// <summary>Space between one field and the next.</summary>
	private const double FieldGap = 18;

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

	internal static Label Error() =>
		new()
		{
			TextColor = Theme.Ember600,
			FontFamily = Theme.Type.Sans,
			FontSize = 14,
			Margin = new Thickness(0, 0, 0, 12),
		};

	internal static Label Heading(string text) =>
		new()
		{
			Text = text,
			TextColor = Theme.Ink.Default,
			FontFamily = Theme.Type.SansBold,
			FontSize = 30,
			Margin = new Thickness(0, 0, 0, 24),
		};

	/// <summary>An explanation under a heading, or an empty-state line.</summary>
	internal static Label Note(string text) =>
		new()
		{
			Text = text,
			TextColor = Theme.Ink.I700,
			FontFamily = Theme.Type.Sans,
			FontSize = 14,
		};

	/// <summary>
	/// A two-way bound entry, wired by hand.
	///
	/// The compiled-binding generator only accepts property access on both
	/// sides, so a setter written as a statement is rejected at build time.
	/// Doing it explicitly keeps the binding AOT-safe without a converter or a
	/// reflection-based path.
	/// </summary>
	internal static Entry Bound<TModel>(
		string placeholder,
		Func<TModel, string> read,
		Action<TModel, string> write,
		bool password = false,
		bool email = false
	)
		where TModel : class
	{
		var entry = Inputs.Entry(placeholder, password, email);

		entry.TextChanged += (sender, args) =>
		{
			if (((Entry)sender!).BindingContext is TModel model)
			{
				write(model, args.NewTextValue ?? string.Empty);
			}
		};

		entry.BindingContextChanged += (sender, _) =>
		{
			if (((Entry)sender!).BindingContext is TModel model)
			{
				((Entry)sender).Text = read(model);
			}
		};

		return entry;
	}

	/// <summary>
	/// Every line of the form as a row of a single grid: a labelled field
	/// contributes two rows, a bare view one. Gaps are margins on the content
	/// rather than empty views between rows, since a spacer is an element the
	/// layout pass measures and arranges in order to draw nothing.
	/// </summary>
	internal static ScrollView Page(params Field[] fields)
	{
		var grid = new Grid { RowSpacing = 0 };

		foreach (var field in fields)
		{
			if (field.Label is { } label)
			{
				Place(grid, Surfaces.MicroLabel(label));
				Space(field.Content, LabelGap, FieldGap);
			}

			Place(grid, field.Content);
		}

		return new ScrollView { Padding = new Thickness(Gutter, 20), Content = grid };
	}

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
