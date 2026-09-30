using CommunityToolkit.Mvvm.ComponentModel;

namespace StoCash.Mobile.ViewModels;

/// <summary>
/// What the user is typing while registering a bank.
///
/// Its own object rather than state on the sheet: a page is a
/// <see cref="BindableObject"/>, and the MVVM generator's observable
/// properties need an ObservableObject to generate against. Keeping form state
/// off the page is also what the other two sheets already do, so all three now
/// read the same way.
///
/// Creating is left to <see cref="SourcesViewModel"/>, which owns the list the
/// new source has to appear in.
/// </summary>
internal sealed partial class CreateSourceViewModel : ObservableObject
{
	[ObservableProperty]
	public partial string DisplayName { get; set; } = string.Empty;

	[ObservableProperty]
	public partial string Sender { get; set; } = string.Empty;

	[ObservableProperty]
	public partial string Mailbox { get; set; } = string.Empty;
}
