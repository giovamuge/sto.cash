using System.Collections.Frozen;

namespace StoCash.Mobile.Ui.Localization;

/// <summary>
/// The same catalogue in English. Its own file so each language stays
/// readable and can be extended by someone who speaks it, without either half
/// pushing the other past the point where it can be reviewed at a glance —
/// the same split the parser's phrase corpora use.
/// </summary>
internal static partial class Strings
{
	private static readonly FrozenDictionary<string, string> English = new Dictionary<
		string,
		string
	>
	{
		[ConnectDesktopOnly] =
			"On a phone: Gmail's forwarding settings and filters only exist on the website, not in the app. Open them on a computer, or in the browser's desktop mode.",
		[AppTagline] = "Reconcile bank transfers from the emails you already get.",
		[CommonEmail] = "email",
		[CommonPassword] = "password",
		[CommonCopy] = "Copy",
		[CommonSave] = "Save",
		[CommonCancel] = "Cancel",
		[CommonShow] = "show",
		[CommonHide] = "hide",
		[CommonGenericError] = "Something went wrong. Try again.",
		[CommonUnavailable] = "We cannot reach sto.cash right now. Try again shortly.",
		[AuthSignIn] = "Sign in",
		[AuthSignUp] = "Create account",
		[AuthHaveAccount] = "Already have an account? Sign in",
		[AuthNoAccount] = "No account yet? Sign up",
		[AuthForgotPassword] = "Forgot your password?",
		[AuthEmailTaken] = "That address is already registered.",
		[AuthPasswordTooShort] = "The password needs at least 8 characters.",
		[AuthDisplayName] = "name (optional)",
		[AuthSignOut] = "Sign out",
		[AccountsTitle] = "Accounts",
		[AccountsNew] = "New account",
		[AccountsName] = "account name",
		[AccountsHolder] = "holder",
		[AccountsNameRequired] = "The account needs a name.",
		[AccountsInvalid] = "It needs a way to be paid: an IBAN with a holder, or PayPal.",
		[AccountsEmpty] = "No accounts yet. Without one, a payer sees no IBAN and no QR.",
		[AccountsDefault] = "default",
		[SourcesTitle] = "Banks",
		[SourcesNew] = "New bank",
		[SourcesSender] = "sender (domain)",
		[SourcesMailbox] = "your email address",
		[SourcesEmpty] = "No banks configured yet.",
		[SettingsTitle] = "Settings",
		[AuthFailed] = "Wrong email or password.",
		[AuthProviderFailed] = "Sign-in did not complete. Try again.",
		[PaymentsTitle] = "Payments",
		[PaymentsNew] = "New payment",
		[PaymentsAmount] = "amount (EUR)",
		[PaymentsPayer] = "name",
		[PaymentsPayerHint] = "Who owes this",
		[PaymentsCreate] = "Create",
		[PaymentsAmountInvalid] = "The amount must be greater than zero.",
		[PaymentsTokenIssued] = "token issued",
		[PaymentsDetail] = "Payment",
		[PaymentsToken] = "token",
		[PaymentsActivity] = "link activity",
		[PaymentsConfirm] = "Confirm received",
		[PaymentsDismiss] = "Back to pending",
		[PaymentsAll] = "All",
		[SourcesDetail] = "Source",
		[SourcesSenderStrip] = "Sender",
		[SourcesStateLabel] = "state",
		[SourcesStatePending] = "Awaiting verification",
		[SourcesStateConnected] = "Connected",
		[SourcesStateDisconnected] = "Disconnected",
		[SourcesAwaitingHint] =
			"A code was emailed to your mailbox with the [StoCash-Verify] marker. Import the filter and it will round-trip back here on its own.",
		[SourcesResendProbe] = "Send again",
		[SourcesProbeSent] = "Probe sent.",
		[SourcesFilterTitle] = "Filter to import",
		[SourcesFilterGmail] = "Settings \u2192 Filters \u2192 Import filters",
		[SourcesFilterSieve] = "Paste into your Sieve manager",
		[SourcesFilterManual] = "Create the rule by hand",
		[SourcesForwardingNote] =
			"Gmail runs forwardTo only for a destination already verified through its own forwarding settings. Importing the filter is not enough.",
		[SourcesTemplates] = "Notification formats",
		[SourcesTemplatesHint] =
			"Paste a real notification, already anonymized, and mark where the values appear with {{amount}}, {{iban}}, {{token}} and {{debtor}}.",
		[SourcesTemplatesEmpty] =
			"No format configured. These are only needed when automatic extraction is not enough.",
		[SourcesTemplatesName] = "name",
		[SourcesTemplatesBody] = "notification text",
		[SourcesTemplatesAdd] = "Add format",
		[SourcesTemplatesNoPlaceholder] = "The text must contain at least one placeholder.",
		[CommonDelete] = "Delete",
		[CommonCopied] = "Copied",
	}.ToFrozenDictionary(StringComparer.Ordinal);

	/// <summary>
	/// Resolved once. The device language does not change while the app is
	/// running without the app being restarted by the system anyway.
	/// </summary>
}
