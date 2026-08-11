using StoCash.Application.Abstractions;
using StoCash.Application.Messaging;
using StoCash.Domain.Notifications;

namespace StoCash.Email.Filters;

/// <summary>
/// Fallback for providers with no importable filter format: human-readable
/// instructions describing the same OR condition the Gmail and Sieve
/// generators encode, for the user to recreate by hand.
/// </summary>
public sealed class ManualFilterGenerator : IMailFilterGenerator
{
	public FilterFormat Format => FilterFormat.Manual;

	public string ContentType => "text/plain";

	public string Generate(MailFilterRequest request)
	{
		var keywordsNote =
			request.ContentKeywords.Count == 0
				? string.Empty
				: $" E il corpo/oggetto contiene una di queste parole: "
					+ $"{string.Join(", ", request.ContentKeywords)}.";

		return $"""
			Il tuo provider email non supporta l'importazione automatica di un filtro.
			Crea manualmente una regola nella tua casella di posta con questi criteri:

			- Condizione: mittente contiene "{request.SenderPattern}"{keywordsNote} OPPURE
			  oggetto contiene "{FilterMarker.VerifyMarker}"
			- Azione: inoltra (forward) a {request.ForwardToAddress}
			""";
	}
}
