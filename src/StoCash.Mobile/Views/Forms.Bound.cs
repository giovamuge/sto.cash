namespace StoCash.Mobile.Views;

/// <summary>Entries kept in step with a view model by hand, for compiled-binding safety.</summary>
internal static partial class Forms
{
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
}
