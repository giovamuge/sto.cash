using StoCash.Application.Validation;
using StoCash.Domain.Payments;

namespace StoCash.Application.Payments;

// Creating a payment: validated, given a unique token, and either saved at
// once or left in the context for a caller that saves it with something else.
public sealed partial class PaymentService
{
	/// <summary>The same, with input a domain guard refuses returned as a result instead of thrown.</summary>
	public Task<Validated<Payment>> TryCreateAsync(
		Guid ownerUserId,
		decimal amount,
		string currency,
		string? expectedPayerIban = null,
		string? callbackUrl = null,
		Guid? payoutAccountId = null,
		string? payerName = null,
		string? description = null,
		PaymentCollection? collection = null,
		PaymentIdempotency? idempotency = null,
		bool test = false,
		CancellationToken cancellationToken = default
	) =>
		Validated.RunAsync(() =>
			CreateAsync(
				ownerUserId,
				amount,
				currency,
				expectedPayerIban,
				callbackUrl,
				payoutAccountId,
				payerName,
				description,
				collection,
				idempotency,
				test,
				cancellationToken
			)
		);

	public async Task<Payment> CreateAsync(
		Guid ownerUserId,
		decimal amount,
		string currency,
		string? expectedPayerIban = null,
		string? callbackUrl = null,
		Guid? payoutAccountId = null,
		string? payerName = null,
		string? description = null,
		PaymentCollection? collection = null,
		PaymentIdempotency? idempotency = null,
		bool test = false,
		CancellationToken cancellationToken = default
	)
	{
		var payment = await AddAsync(
			ownerUserId,
			amount,
			currency,
			expectedPayerIban,
			callbackUrl,
			payoutAccountId,
			payerName,
			description,
			collection,
			cancellationToken
		);

		if (test)
		{
			payment.MarkAsTest();
		}

		if (idempotency is null)
		{
			await dbContext.SaveChangesAsync(cancellationToken);
			return payment;
		}

		payment.RecordIdempotency(idempotency.Key, idempotency.Fingerprint);
		return await SaveIdempotentAsync(payment, idempotency.Key, cancellationToken);
	}

	/// <summary>
	/// Validates the payment and adds it to the context without saving, for a
	/// caller whose own change must land in the same save — a payment code
	/// counting the payment it just created, so neither exists without the other.
	/// </summary>
	public async Task<Payment> AddAsync(
		Guid ownerUserId,
		decimal amount,
		string currency,
		string? expectedPayerIban = null,
		string? callbackUrl = null,
		Guid? payoutAccountId = null,
		string? payerName = null,
		string? description = null,
		PaymentCollection? collection = null,
		CancellationToken cancellationToken = default
	)
	{
		var token = await GenerateUniqueTokenAsync(cancellationToken);
		var now = timeProvider.GetUtcNow();

		var payment = Payment.Create(
			ownerUserId,
			amount,
			currency,
			token,
			now,
			ExpirationFor(collection?.DueDate, now),
			expectedPayerIban,
			callbackUrl,
			payoutAccountId,
			payerName,
			description
		);

		if (collection is not null)
		{
			payment.AttachCollection(collection);
		}

		dbContext.Payments.Add(payment);
		return payment;
	}
}
