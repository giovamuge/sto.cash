using StoCash.Mobile.Client.Contracts;

namespace StoCash.Mobile.ViewModels;

/// <summary>
/// What Home last drew, so a visit that reads the same again draws nothing:
/// a rebuild of identical content still costs the main thread frames, and on
/// a phone it lands in the middle of the tab's own transition.
/// </summary>
internal sealed partial class HomeViewModel
{
	/// <summary>The contracts are flat records, so equality here is equality of content.</summary>
	private sealed record State(
		IReadOnlyList<PayoutAccountResponse> Accounts,
		IReadOnlyList<NotificationSourceResponse> Sources,
		IReadOnlyList<PaymentResponse> Payments,
		IReadOnlyList<ScheduleResponse> Recurring,
		string? ProfileLink,
		string? OwnerName
	);

	private State Snapshot() =>
		new(Accounts, _sources, _payments, Recurring, ProfileLink, OwnerName);

	private static bool Same(State a, State b) =>
		a.ProfileLink == b.ProfileLink
		&& a.OwnerName == b.OwnerName
		&& a.Accounts.SequenceEqual(b.Accounts)
		&& a.Sources.SequenceEqual(b.Sources)
		&& a.Payments.SequenceEqual(b.Payments)
		&& a.Recurring.SequenceEqual(b.Recurring);
}
