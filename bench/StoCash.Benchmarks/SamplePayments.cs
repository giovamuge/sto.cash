using StoCash.Api.Contracts;

namespace StoCash.Benchmarks;

/// <summary>
/// Payment responses as a console list shows them: every status, some with a
/// payer, a description, a due date or a callback and some without, so the
/// serializer meets nulls and optional fields in the proportions a ledger has.
/// </summary>
internal static class SamplePayments
{
	public static List<PaymentResponse> Create(int count)
	{
		var now = SampleNotifications.ReceivedAt;
		var payments = new List<PaymentResponse>(count);

		for (var index = 0; index < count; index++)
		{
			var status = (PaymentStatus)(index % Enum.GetValues<PaymentStatus>().Length);
			payments.Add(
				new PaymentResponse(
					Guid.NewGuid(),
					PaymentTokenGenerator.Generate(),
					10m + index,
					"EUR",
					index % 3 == 0 ? "IT60X0542811101000000123456" : null,
					status,
					now.AddDays(-index),
					now.AddDays(30 - index),
					status == PaymentStatus.Paid ? now.AddDays(-index + 1) : null,
					index % 7 == 0 ? "https://example.com/hooks/stocash?ref={token}" : null,
					index % 14 == 0 ? now : null,
					index % 2 == 0 ? Guid.NewGuid() : null,
					$"Cliente {index}",
					index % 2 == 0 ? "Affitto marzo, quota 1/12" : null,
					index % 4 == 0 ? DateOnly.FromDateTime(now.AddDays(index).DateTime) : null,
					index % 3 == 0 ? $"cliente{index}@example.com" : null,
					index % 2 == 0,
					null,
					null,
					null,
					null,
					true,
					status == PaymentStatus.Paid ? SettlementEvidence.Email : null,
					null,
					null
				)
			);
		}

		return payments;
	}
}
