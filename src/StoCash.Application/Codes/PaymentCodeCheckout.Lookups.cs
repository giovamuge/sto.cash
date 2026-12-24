using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Codes;
using StoCash.Domain.Payments;
using StoCash.Domain.Profiles;

namespace StoCash.Application.Codes;

// Finding the code behind a link, and the payments it already made.
public sealed partial class PaymentCodeCheckout
{
	private async Task<(PayeeProfile, PaymentCode)?> LoadAsync(
		string slug,
		string code,
		bool tracked,
		CancellationToken cancellationToken
	)
	{
		var normalizedSlug = ProfileSlug.Normalize(slug);
		var normalizedCode = PaymentCodeValue.Normalize(code);
		if (normalizedSlug is null || normalizedCode is null)
		{
			return null;
		}

		var profile = await dbContext
			.PayeeProfiles.AsNoTracking()
			.SingleOrDefaultAsync(
				candidate => candidate.Slug == normalizedSlug && candidate.IsPublished,
				cancellationToken
			);
		if (profile is null)
		{
			return null;
		}

		var codes = tracked ? dbContext.PaymentCodes : dbContext.PaymentCodes.AsNoTracking();
		var paymentCode = await codes.SingleOrDefaultAsync(
			candidate =>
				candidate.OwnerUserId == profile.OwnerUserId && candidate.Code == normalizedCode,
			cancellationToken
		);
		return paymentCode is null ? null : (profile, paymentCode);
	}

	private Task<Payment?> FindByReferenceAsync(
		Guid codeId,
		string reference,
		CancellationToken cancellationToken
	) =>
		dbContext
			.Payments.AsNoTracking()
			.SingleOrDefaultAsync(
				payment => payment.PaymentCodeId == codeId && payment.Reference == reference,
				cancellationToken
			);

	private Task<int> CountPendingAsync(Guid codeId, CancellationToken cancellationToken) =>
		dbContext.Payments.CountAsync(
			payment =>
				payment.PaymentCodeId == codeId
				&& (
					payment.Status == PaymentStatus.Pending
					|| payment.Status == PaymentStatus.NeedsReview
				),
			cancellationToken
		);

	private static string Describe(PaymentCode code, int quantity) =>
		quantity == 1 ? code.Title : Truncate($"{code.Title} × {quantity}");

	private static string Truncate(string text) =>
		text.Length <= Payment.DescriptionMaxLength ? text : text[..Payment.DescriptionMaxLength];

	private static CodeCheckoutResult Invalid(string problem) =>
		new(CodeCheckoutStatus.Invalid, Problem: problem);
}
