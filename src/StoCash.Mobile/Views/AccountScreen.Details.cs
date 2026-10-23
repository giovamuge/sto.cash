using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>What payers see of an account, each value a tap away from the clipboard.</summary>
internal sealed partial class AccountScreen
{
	private static IEnumerable<View> Details(PayoutAccountResponse account, PayoutKind kind)
	{
		yield return Rows.Row(
			account.DisplayName,
			Strings.Web($"payoutMethods.kind.{PayoutMethodPage.Key(kind)}")
				+ (account.IsDefault ? $" · {Strings.Web("payoutMethods.default")}" : ""),
			leading: Marks.Method(kind, 30)
		);

		if (account.Iban is { } iban)
		{
			yield return Copyable(Strings.Web("payoutMethods.iban"), IbanText.Format(iban), true);
			if (account.HolderName is { Length: > 0 } holder)
			{
				yield return Copyable(
					Typography.Sentence(Strings.Web("payoutMethods.holderName")),
					holder
				);
			}
			yield break;
		}

		var link = PaymentLinks.For(kind, PayoutKinds.HandleOf(account) ?? "");
		yield return Rows.Row(
			PaymentLinks.Display(link),
			tapped: () => _ = Launcher.Default.OpenAsync(link)
		);
	}

	private static View Copyable(string label, string value, bool mono = false) =>
		Rows.Value(label, value, () => _ = Clipboard.Default.SetTextAsync(value), mono);
}
