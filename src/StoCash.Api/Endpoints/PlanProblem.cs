namespace StoCash.Api.Endpoints;

/// <summary>
/// The refusal for something the account's plan does not include. One code,
/// <c>plan_limit</c>, so a client can offer the upgrade wherever it appears.
/// </summary>
internal static class PlanProblem
{
	internal const string Code = "plan_limit";

	internal static IResult PaymentsUsed() =>
		ApiProblem.Forbidden(Code, "This plan's payment requests for the month are used up.");

	internal static IResult Mailboxes() =>
		ApiProblem.Forbidden(Code, "This plan has no room for another mailbox.");

	internal static IResult BankFeed() =>
		ApiProblem.Forbidden(Code, "Connecting a bank account needs the Pro plan.");
}
