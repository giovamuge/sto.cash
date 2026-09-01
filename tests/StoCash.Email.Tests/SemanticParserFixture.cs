namespace StoCash.Email.Tests;

/// <summary>
/// The parser wired the way composition wires it, so these tests exercise the
/// real path: deterministic extraction first, interpretation on top.
/// </summary>
public static class SemanticParserFixture
{
	public static DateTimeOffset ReceivedAt { get; } = new(2026, 3, 12, 12, 0, 0, TimeSpan.Zero);

	private static readonly SemanticEmailParser Parser = new(
		new DeterministicEmailParser(),
		new TransactionInterpreter(TestOptions.SemanticParsing()),
		TestOptions.SemanticParsing()
	);

	public static PaymentNotification? Parse(string body, string? subject = null) =>
		Parser.Parse(new EmailMessage("service@bank.example", subject, body, ReceivedAt));
}
