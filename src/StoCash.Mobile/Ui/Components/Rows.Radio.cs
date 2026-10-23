namespace StoCash.Mobile.Ui.Components;

/// <summary>
/// One option of several, as radio rows: a ring on the leading edge, filled
/// in the accent for the chosen one. A group repaints its rings in place when
/// the choice changes — nothing is rebuilt, so what was typed nearby stays.
/// </summary>
internal static partial class Rows
{
	public static View Radio(string title, string? subtitle, bool selected, Action chosen)
	{
		var ring = Ring();
		Paint(ring, selected);
		return Row(title, subtitle, leading: ring, tapped: chosen, chevron: false);
	}

	public static View RadioGroup<T>(
		string? header,
		string? footer,
		IReadOnlyList<(T Value, string Title, string? Subtitle)> options,
		T selected,
		Action<T> changed
	)
	{
		var rings = new Border[options.Count];
		var rows = new View[options.Count];
		for (var index = 0; index < options.Count; index++)
		{
			var (value, title, subtitle) = options[index];
			var ring = rings[index] = Ring();
			Paint(ring, EqualityComparer<T>.Default.Equals(value, selected));
			rows[index] = Row(
				title,
				subtitle,
				leading: ring,
				tapped: () =>
				{
					for (var other = 0; other < rings.Length; other++)
					{
						Paint(
							rings[other],
							EqualityComparer<T>.Default.Equals(options[other].Value, value)
						);
					}
					changed(value);
				},
				chevron: false
			);
		}

		return Group(header, footer, rows);
	}

	private static Border Ring()
	{
		var ring = new Border
		{
			WidthRequest = 22,
			HeightRequest = 22,
			StrokeShape = new RoundRectangle { CornerRadius = 11 },
			BackgroundColor = Theme.Role.Surface,
			VerticalOptions = LayoutOptions.Center,
		};
		AutomationProperties.SetIsInAccessibleTree(ring, false);
		return ring;
	}

	/// <summary>Selected: a thick accent ring that reads as a filled dot.</summary>
	private static void Paint(Border ring, bool selected)
	{
		ring.Stroke = selected ? Theme.Role.Accent : Theme.Role.Tertiary;
		ring.StrokeThickness = selected ? 7 : 1.5;
	}
}
