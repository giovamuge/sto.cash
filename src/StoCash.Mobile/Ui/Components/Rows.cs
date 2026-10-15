using StoCash.Mobile.Ui.Behaviors;

namespace StoCash.Mobile.Ui.Components;

/// <summary>
/// iOS inset-grouped lists: rows on one rounded surface, separated by
/// hairlines inset from the leading edge, a small header above and an
/// optional footnote below. The structure the HIG and iOS Settings use for
/// anything that is a list of things or of options — instead of a bordered
/// card per item.
/// </summary>
internal static partial class Rows
{
	private const double Inset = 16;

	/// <summary>A group of rows. Null rows are skipped, so callers can write conditions inline.</summary>
	public static View Group(string? header, string? footer, params View?[] rows)
	{
		var stack = new VerticalStackLayout();
		if (header is not null)
		{
			var label = Typography.Footnote(header.ToUpperInvariant(), Theme.Role.Tertiary);
			label.Margin = new Thickness(Inset, 0, Inset, 6);
			SemanticProperties.SetHeadingLevel(label, SemanticHeadingLevel.Level2);
			SemanticProperties.SetDescription(label, header);
			stack.Children.Add(label);
		}

		var body = new VerticalStackLayout();
		foreach (var row in rows)
		{
			if (row is null)
			{
				continue;
			}

			if (body.Children.Count > 0)
			{
				body.Children.Add(
					new BoxView
					{
						HeightRequest = 0.5,
						Color = Theme.Role.Separator,
						Margin = new Thickness(Inset, 0, 0, 0),
					}
				);
			}
			body.Children.Add(row);
		}

		stack.Children.Add(
			new Border
			{
				BackgroundColor = Theme.Role.Surface,
				StrokeThickness = 0,
				StrokeShape = new RoundRectangle { CornerRadius = 14 },
				Content = body,
			}
		);

		if (footer is not null)
		{
			var note = Typography.Footnote(footer);
			note.Margin = new Thickness(Inset, 6, Inset, 0);
			stack.Children.Add(note);
		}

		return stack;
	}
}
