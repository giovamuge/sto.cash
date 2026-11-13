using System.Collections.Frozen;
using System.Globalization;

namespace StoCash.Mobile.Ui.Localization;

/// <summary>
/// Italian and English, as the web console carries them.
///
/// A C# table rather than .resx: resx is XML, and the satellite-assembly
/// lookup behind it is exactly the reflection this app publishes AOT to avoid.
/// Two frozen dictionaries cost one allocation each at startup and answer in
/// constant time, which is all a catalogue this size needs.
///
/// The key set is shared, so a string present in one language and missing from
/// the other shows up as the key on screen — the same failure mode the web
/// has, and the reason its own test asserts parity. See StringsTests.
/// </summary>
internal static partial class Strings
{
	public const string AppTagline = "app.tagline";
	public const string CommonEmail = "common.email";
	public const string CommonPassword = "common.password";
	public const string CommonCopy = "common.copy";
	public const string CommonSave = "common.save";
	public const string CommonCancel = "common.cancel";
	public const string CommonShow = "common.show";
	public const string CommonHide = "common.hide";
	public const string CommonGenericError = "common.genericError";
	public const string CommonUnavailable = "common.unavailable";
	public const string AuthSignIn = "auth.signIn";
	public const string AuthSignUp = "auth.signUp";
	public const string AuthHaveAccount = "auth.haveAccount";
	public const string AuthNoAccount = "auth.noAccount";
	public const string AuthForgotPassword = "auth.forgotPassword";
	public const string AuthEmailTaken = "auth.emailTaken";
	public const string AuthPasswordTooShort = "auth.passwordTooShort";
	public const string AuthDisplayName = "auth.displayName";
	public const string AuthSignOut = "auth.signOut";
	public const string AccountsTitle = "accounts.title";
	public const string AccountsNew = "accounts.new";
	public const string AccountsName = "accounts.name";
	public const string AccountsHolder = "accounts.holder";
	public const string AccountsNameRequired = "accounts.nameRequired";
	public const string AccountsInvalid = "accounts.invalid";
	public const string AccountsEmpty = "accounts.empty";
	public const string AccountsDefault = "accounts.default";
	public const string SourcesTitle = "sources.title";
	public const string SourcesNew = "sources.new";
	public const string SourcesSender = "sources.sender";
	public const string SourcesMailbox = "sources.mailbox";
	public const string SourcesEmpty = "sources.empty";
	public const string SettingsTitle = "settings.title";

	public const string AuthFailed = "auth.failed";
	public const string PaymentsTitle = "payments.title";
	public const string PaymentsNew = "payments.new";
	public const string PaymentsAmount = "payments.amount";
	public const string PaymentsPayer = "payments.payer";
	public const string PaymentsPayerHint = "payments.payerHint";
	public const string PaymentsCreate = "payments.create";
	public const string PaymentsAmountInvalid = "payments.amountInvalid";
	public const string PaymentsTokenIssued = "payments.tokenIssued";
	public const string PaymentsDetail = "payments.detail";
	public const string PaymentsToken = "payments.token";
	public const string PaymentsActivity = "payments.activity";
	public const string PaymentsConfirm = "payments.confirm";
	public const string PaymentsDismiss = "payments.dismiss";
	public const string PaymentsAll = "payments.all";

	public const string SourcesDetail = "sources.detail";
	public const string SourcesSenderStrip = "sources.senderStrip";
	public const string SourcesStateLabel = "sources.stateLabel";
	public const string SourcesStatePending = "sources.state.pending";
	public const string SourcesStateConnected = "sources.state.connected";
	public const string SourcesStateDisconnected = "sources.state.disconnected";
	public const string SourcesAwaitingHint = "sources.awaitingHint";
	public const string SourcesResendProbe = "sources.resendProbe";
	public const string SourcesProbeSent = "sources.probeSent";
	public const string SourcesFilterTitle = "sources.filter.title";
	public const string SourcesFilterGmail = "sources.filter.gmail";
	public const string SourcesFilterSieve = "sources.filter.sieve";
	public const string SourcesFilterManual = "sources.filter.manual";
	public const string SourcesForwardingNote = "sources.filter.forwardingNote";
	public const string SourcesTemplates = "sources.templates.title";
	public const string SourcesTemplatesHint = "sources.templates.hint";
	public const string SourcesTemplatesEmpty = "sources.templates.empty";
	public const string SourcesTemplatesName = "sources.templates.name";
	public const string SourcesTemplatesBody = "sources.templates.bodyText";
	public const string SourcesTemplatesAdd = "sources.templates.add";
	public const string SourcesTemplatesNoPlaceholder = "sources.templates.noPlaceholder";
	public const string CommonDelete = "common.delete";
	public const string CommonCopied = "common.copied";
	public const string ConnectDesktopOnly = "connect.desktopOnly";

	private static readonly FrozenDictionary<string, string> Italian = new Dictionary<
		string,
		string
	>
	{
		[ConnectDesktopOnly] =
			"Da telefono: le impostazioni di inoltro e i filtri di Gmail esistono solo sul sito, non nell'app. Aprili dal computer, oppure dal browser in versione desktop.",
		[AppTagline] = "Riconcilia i bonifici dalle email che ricevi già.",
		[CommonEmail] = "email",
		[CommonPassword] = "password",
		[CommonCopy] = "Copia",
		[CommonSave] = "Salva",
		[CommonCancel] = "Annulla",
		[CommonShow] = "mostra",
		[CommonHide] = "nascondi",
		[CommonGenericError] = "Qualcosa è andato storto. Riprova.",
		[CommonUnavailable] = "Non riusciamo a contattare sto.cash. Riprova fra poco.",
		[AuthSignIn] = "Entra",
		[AuthSignUp] = "Crea account",
		[AuthHaveAccount] = "Hai già un account? Entra",
		[AuthNoAccount] = "Non hai un account? Registrati",
		[AuthForgotPassword] = "Password dimenticata?",
		[AuthEmailTaken] = "Questo indirizzo è già registrato.",
		[AuthPasswordTooShort] = "La password deve avere almeno 8 caratteri.",
		[AuthDisplayName] = "nome (facoltativo)",
		[AuthSignOut] = "Esci",
		[AccountsTitle] = "Conti",
		[AccountsNew] = "Nuovo conto",
		[AccountsName] = "nome del conto",
		[AccountsHolder] = "intestatario",
		[AccountsNameRequired] = "Serve un nome per il conto.",
		[AccountsInvalid] = "Serve almeno un modo per ricevere: IBAN con intestatario, o PayPal.",
		[AccountsEmpty] = "Nessun conto. Senza, chi paga non vede né IBAN né QR.",
		[AccountsDefault] = "predefinito",
		[SourcesTitle] = "Banche",
		[SourcesNew] = "Nuova banca",
		[SourcesSender] = "mittente (dominio)",
		[SourcesMailbox] = "il tuo indirizzo email",
		[SourcesEmpty] = "Nessuna banca configurata.",
		[SettingsTitle] = "Impostazioni",
		[AuthFailed] = "Email o password non corretti.",
		[PaymentsTitle] = "Pagamenti",
		[PaymentsNew] = "Nuovo pagamento",
		[PaymentsAmount] = "importo (EUR)",
		[PaymentsPayer] = "nominativo",
		[PaymentsPayerHint] = "Chi deve pagare",
		[PaymentsCreate] = "Crea",
		[PaymentsAmountInvalid] = "L'importo deve essere maggiore di zero.",
		[PaymentsTokenIssued] = "token emesso",
		[PaymentsDetail] = "Pagamento",
		[PaymentsToken] = "token",
		[PaymentsActivity] = "attività del link",
		[PaymentsConfirm] = "Conferma incassato",
		[PaymentsDismiss] = "Rimetti in attesa",
		[PaymentsAll] = "Tutti",
		[SourcesDetail] = "Sorgente",
		[SourcesSenderStrip] = "Mittente",
		[SourcesStateLabel] = "stato",
		[SourcesStatePending] = "In attesa di verifica",
		[SourcesStateConnected] = "Collegato",
		[SourcesStateDisconnected] = "Scollegato",
		[SourcesAwaitingHint] =
			"Un codice \u00e8 stato inviato alla tua casella con il marcatore [StoCash-Verify]. Importa il filtro e torner\u00e0 qui da solo.",
		[SourcesResendProbe] = "Invia di nuovo",
		[SourcesProbeSent] = "Probe inviato.",
		[SourcesFilterTitle] = "Filtro da importare",
		[SourcesFilterGmail] = "Impostazioni \u2192 Filtri \u2192 Importa filtri",
		[SourcesFilterSieve] = "Incolla nel tuo gestore Sieve",
		[SourcesFilterManual] = "Crea la regola a mano",
		[SourcesForwardingNote] =
			"Gmail esegue forwardTo solo verso un indirizzo gi\u00e0 verificato nelle sue impostazioni di inoltro. Importare il filtro non basta.",
		[SourcesTemplates] = "Formati di notifica",
		[SourcesTemplatesHint] =
			"Incolla una notifica reale, gi\u00e0 anonimizzata, e segna dove compaiono i valori con {{amount}}, {{iban}}, {{token}} e {{debtor}}.",
		[SourcesTemplatesEmpty] =
			"Nessun formato configurato. Servono solo quando l'estrazione automatica non basta.",
		[SourcesTemplatesName] = "nome",
		[SourcesTemplatesBody] = "testo della notifica",
		[SourcesTemplatesAdd] = "Aggiungi formato",
		[SourcesTemplatesNoPlaceholder] = "Il testo deve contenere almeno un segnaposto.",
		[CommonDelete] = "Elimina",
		[CommonCopied] = "Copiato",
	}.ToFrozenDictionary(StringComparer.Ordinal);

	private static FrozenDictionary<string, string>? _current;

	/// <summary>
	/// Resolved on first use, not in a field initialiser.
	///
	/// The two catalogues live in separate files, and static field
	/// initialisers across the parts of a partial class run in an order the
	/// language does not pin down — so a field reading another one can run
	/// first and read null. It did: the app terminated on launch with a
	/// NullReferenceException raised from here. Deferring removes the
	/// ordering question rather than depending on the answer.
	/// </summary>
	private static FrozenDictionary<string, string> Current => _current ??= Select();

	public static string Get(string key) => Current.TryGetValue(key, out var text) ? text : key;

	/// <summary>Italian is the default, as it is on the web.</summary>
	private static FrozenDictionary<string, string> Select() =>
		CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en" ? English : Italian;

	internal static IReadOnlyCollection<string> ItalianKeys => Italian.Keys;

	internal static IReadOnlyCollection<string> EnglishKeys => English.Keys;
}
