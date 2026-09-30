namespace StoCash.Mobile.Services;

/// <summary>
/// The two crossings of the sign-in boundary, as a dependency rather than as
/// callbacks a view model exposes for someone else to fill in.
///
/// The callback shape was tried and produced the same defect three times: a
/// property declared, invoked, and never assigned — so a correct password
/// stored a token and did nothing, an expired session showed an empty list,
/// and creating a payment never refreshed the ledger. All three compiled, all
/// three failed silently. A constructor parameter cannot be forgotten.
/// </summary>
internal interface ISessionFlow
{
	/// <summary>A session now exists: show the app.</summary>
	Task EnteredAsync();

	/// <summary>
	/// There is no usable session any more — signed out, or the API stopped
	/// accepting it. The credential is dropped and sign-in is shown.
	/// </summary>
	Task LeftAsync();
}
