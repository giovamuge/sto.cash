using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Payments;

namespace StoCash.Infrastructure.Persistence;

/// <summary>The named query filter on payments, and the ways round it.</summary>
public static class PaymentFilters
{
	/// <summary>Only live payments; see PaymentConfiguration.</summary>
	public const string Live = "Live";

	/// <summary>Live and test payments alike: for writes that must reach both, such as deleting an account.</summary>
	public static IQueryable<Payment> AllPayments(this StoCashDbContext context) =>
		context.Payments.IgnoreQueryFilters([Live]);

	/// <summary>The payments of one mode: what a test key, or anyone else, may see.</summary>
	public static IQueryable<Payment> PaymentsIn(this StoCashDbContext context, bool test) =>
		test ? context.AllPayments().Where(payment => payment.IsTest) : context.Payments;
}
