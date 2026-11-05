namespace StoCash.Email.Tests;

/// <summary>
/// A notification body is attacker-influenced: anyone who can get a message
/// into the ingestion mailbox chooses its bytes. What makes that worse than a
/// bad parse is the retry rule — the mailbox checkpoint only advances past a
/// message that was handled, so a message that kills the run is re-read on
/// every run afterwards, and one malformed mail stops every later one.
///
/// So the bar here is not "parses correctly", it is "cannot take the process
/// or the cycle down".
/// </summary>
public class SemanticEmailParserHostileInputTests
{
	private static string Digits(int length) => new('1', length);

	/// <summary>
	/// This used to size a stack buffer from the captured text and abort the
	/// test host outright. A stack overflow cannot be caught, so the guard has
	/// to be a length check before the buffer, not a try/catch after it.
	/// </summary>
	[Fact]
	public void Parse_SurvivesADigitRunLongerThanTheStack()
	{
		var notification = SemanticParserFixture.Parse(
			$"Hai ricevuto un bonifico di {Digits(4_000_000)} EUR"
		);

		Assert.Null(notification?.Amount);
	}

	/// <summary>
	/// The same run behind an explicit label, which the deterministic pass is
	/// the one to read.
	/// </summary>
	[Fact]
	public void Parse_SurvivesADigitRunTooLargeForADecimal()
	{
		var notification = SemanticParserFixture.Parse($"Importo: {Digits(400_000)} EUR");

		Assert.Null(notification?.Amount);
	}

	[Fact]
	public void Parse_StillReadsARealAmountFromTheSameMessage()
	{
		var notification = SemanticParserFixture.Parse(
			$"Riferimento {Digits(5_000)}\nHai ricevuto un bonifico di 1.234.567,89 EUR"
		);

		Assert.NotNull(notification);
		Assert.Equal(1234567.89m, notification.Amount);
	}

	/// <summary>
	/// The length cap has to sit above every amount a bank actually writes, or
	/// it would quietly turn a real notification into an unparsable one.
	/// </summary>
	[Theory]
	[InlineData("999.999.999.999,99 EUR", 999999999999.99)]
	[InlineData("1.234.567,89 EUR", 1234567.89)]
	[InlineData("1,234,567.89 EUR", 1234567.89)]
	[InlineData("0,01 EUR", 0.01)]
	public void Parse_AcceptsTheLargestAmountsBanksActuallyWrite(string written, double expected)
	{
		var notification = SemanticParserFixture.Parse($"Hai ricevuto un bonifico di {written}");

		Assert.NotNull(notification);
		Assert.Equal((decimal)expected, notification.Amount);
	}

	[Fact]
	public void Parse_SurvivesADigitRunInsideAPdfAttachment()
	{
		var parser = new SemanticEmailParser(
			new DeterministicEmailParser(),
			new TransactionInterpreter(TestOptions.SemanticParsing()),
			TestOptions.SemanticParsing()
		);

		var notification = parser.Parse(
			new EmailMessage(
				"service@bank.example",
				"Contabile",
				"Hai ricevuto un bonifico.",
				SemanticParserFixture.ReceivedAt,
				[$"Importo {Digits(2_000_000)} EUR"]
			)
		);

		Assert.Null(notification?.Amount);
	}

	/// <summary>
	/// Each of these made one pass rescan the rest of the text from every
	/// position it failed at. Bounded in time rather than in count: the point
	/// is that the run finishes, and a quadratic pass over this much markup
	/// takes minutes.
	/// </summary>
	[Theory]
	[InlineData("<style>")]
	[InlineData("<script x>")]
	[InlineData("<")]
	public void Parse_FinishesQuicklyOnMarkupThatNeverCloses(string repeated)
	{
		var body =
			"<div>Hai ricevuto un bonifico di 10,00 EUR</div>"
			+ string.Concat(Enumerable.Repeat(repeated, 40_000));

		var elapsed = System.Diagnostics.Stopwatch.StartNew();
		var notification = SemanticParserFixture.Parse(body);
		elapsed.Stop();

		Assert.True(elapsed.Elapsed < TimeSpan.FromSeconds(5), $"took {elapsed.Elapsed}");
		Assert.Equal(10.00m, notification?.Amount);
	}

	[Fact]
	public void Parse_ReadsOnlyTheFirstPartOfAnOversizedBody()
	{
		var body = "Hai ricevuto un bonifico di 10,00 EUR\n" + new string('x', 5 * 1024 * 1024);

		var elapsed = System.Diagnostics.Stopwatch.StartNew();
		var notification = SemanticParserFixture.Parse(body);
		elapsed.Stop();

		Assert.True(elapsed.Elapsed < TimeSpan.FromSeconds(5), $"took {elapsed.Elapsed}");
		Assert.Equal(10.00m, notification?.Amount);
	}
}
