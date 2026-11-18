using System.Collections.Frozen;

namespace StoCash.Mobile.Ui.Localization;

/// <summary>The Italian texts: the default, as on the web. English is beside it.</summary>
internal static partial class Strings
{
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
		[AuthProviderFailed] = "Accesso non completato. Riprova.",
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
}
