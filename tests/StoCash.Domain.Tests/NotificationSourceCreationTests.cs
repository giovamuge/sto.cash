namespace StoCash.Domain.Tests;

public class NotificationSourceCreationTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private static NotificationSource CreateSource(
		FilterFormat format = FilterFormat.Gmail,
		IReadOnlyList<string>? contentKeywords = null
	) =>
		NotificationSource.Create(
			Guid.NewGuid(),
			"Intesa Sanpaolo",
			"@intesasanpaolo.it",
			format,
			"user@gmail.com",
			"VRFYX7K29Q4M",
			Now,
			contentKeywords
		);

	[Fact]
	public void Create_StartsInPendingState()
	{
		var source = CreateSource();

		Assert.Equal(EmailConnectionState.Pending, source.State);
		Assert.Null(source.VerifiedAt);
	}

	[Fact]
	public void Create_WithoutKeywords_HasEmptyContentKeywords()
	{
		var source = CreateSource();

		Assert.Empty(source.ContentKeywords);
	}

	[Fact]
	public void Create_TrimsAndDropsBlankKeywords()
	{
		var source = CreateSource(
			contentKeywords: ["  bonifico in entrata  ", "", "   ", "pagamento"]
		);

		Assert.Equal(["bonifico in entrata", "pagamento"], source.ContentKeywords);
	}

	[Fact]
	public void Create_WithoutLabels_LeavesThemNull()
	{
		var source = CreateSource();

		Assert.Null(source.AmountLabel);
		Assert.Null(source.IbanLabel);
		Assert.Null(source.DebtorLabel);
	}

	[Fact]
	public void Create_TrimsLabelsAndDropsBlankOnes()
	{
		var source = NotificationSource.Create(
			Guid.NewGuid(),
			"Fineco",
			"@finecobank.com",
			FilterFormat.Manual,
			"user@gmail.com",
			"VRFYX7K29Q4M",
			Now,
			amountLabel: "  Importo  ",
			ibanLabel: "   ",
			debtorLabel: "  Ordinante  "
		);

		Assert.Equal("Importo", source.AmountLabel);
		Assert.Null(source.IbanLabel);
		Assert.Equal("Ordinante", source.DebtorLabel);
	}

	[Theory]
	[InlineData("service@finecobank.com", true)]
	[InlineData("SERVICE@FINECOBANK.COM", true)]
	[InlineData("no-reply@revolut.com", false)]
	public void MatchesSender_IsCaseInsensitiveSubstringMatch(string from, bool expected)
	{
		var source = CreateSource();
		var fineco = NotificationSource.Create(
			Guid.NewGuid(),
			"Fineco",
			"@finecobank.com",
			FilterFormat.Manual,
			"user@gmail.com",
			"VRFY00000001",
			Now
		);

		Assert.Equal(expected, fineco.MatchesSender(from));
		// Sanity: Intesa's own pattern never matches these addresses.
		Assert.False(source.MatchesSender(from));
	}
}
