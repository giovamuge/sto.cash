namespace StoCash.Application.Messaging;

/// <summary>
/// What kind of event a notification describes, from the point of view of the
/// account StoCash is watching. This is what separates "money arrived" from
/// the many other things a bank emails about, and only <see cref="Credit"/>
/// can settle a pending payment on its own.
///
/// <see cref="Unknown"/> is not a classification failure to be punished: it
/// means no opinion, which is exactly what a purely deterministic parse
/// produces, and reconciliation treats it the way it always has.
/// </summary>
public enum TransactionKind
{
	/// <summary>No opinion — either not classified, or classified too weakly.</summary>
	Unknown,

	/// <summary>Money in: accredito, bonifico ricevuto, incoming transfer.</summary>
	Credit,

	/// <summary>Money out: addebito, pagamento effettuato, outgoing transfer.</summary>
	Debit,

	/// <summary>Rimborso / storno / refund / reversal.</summary>
	Refund,

	/// <summary>Commissione, spese, canone — a charge, not the transfer itself.</summary>
	Fee,

	/// <summary>Operazione rifiutata / respinta / declined / failed.</summary>
	Rejected,

	/// <summary>A balance or statement notice carrying no transaction of its own.</summary>
	BalanceUpdate,

	/// <summary>Confidently not a transaction at all (marketing, service notice).</summary>
	NotATransaction,
}
