using System.Text;
using StoCash.Domain.Payouts;

namespace StoCash.Domain.Tests;

/// <summary>The console's web/lib/pay/epc.test.ts cases, one for one.</summary>
public class EpcPayloadTests
{
	private static string Base(
		decimal? amount = 42.5m,
		string holder = "Anna Rossi",
		string iban = "IT60X0542811101000000123456",
		string reference = "PAYX7K29Q4M",
		string? bic = null
	) => EpcPayload.Build(holder, iban, amount, reference, bic)!;

	[Fact]
	public void Emits_TheTwelveLinesTheStandardDefines_InOrder()
	{
		var lines = Base().Split('\n');

		Assert.Equal(12, lines.Length);
		Assert.Equal("BCD", lines[0]);
		Assert.Equal("002", lines[1]);
		Assert.Equal("1", lines[2]);
		Assert.Equal("SCT", lines[3]);
		Assert.Equal("Anna Rossi", lines[5]);
		Assert.Equal("IT60X0542811101000000123456", lines[6]);
		Assert.Equal("EUR42.50", lines[7]);
	}

	[Fact]
	public void PutsTheToken_InTheUnstructuredRemittanceField()
	{
		var lines = Base().Split('\n');

		Assert.Equal("", lines[9]);
		Assert.Equal("PAYX7K29Q4M", lines[10]);
	}

	[Fact]
	public void AlwaysFormatsTheAmount_WithTwoDecimals()
	{
		Assert.Contains("EUR5.00", Base(5m));
		Assert.Contains("EUR1234.50", Base(1234.5m));
	}

	[Fact]
	public void LeavesTheAmountEmpty_WhenThereIsNone()
	{
		Assert.Equal("", Base(amount: null).Split('\n')[7]);
	}

	[Fact]
	public void StripsSpacesFromAPastedIban_AndUpperCasesIt()
	{
		Assert.Contains(
			"IT60X0542811101000000123456",
			Base(iban: "it60 x054 2811 1010 0000 0123 456")
		);
	}

	[Fact]
	public void LeavesTheBicLineEmpty_WhenNoneIsConfigured()
	{
		Assert.Equal("", Base().Split('\n')[4]);
		Assert.Equal("UNCCITMM", Base(bic: "unccitmm").Split('\n')[4]);
	}

	[Fact]
	public void StaysWithinTheByteLimit_ForOrdinaryInput()
	{
		Assert.True(Encoding.UTF8.GetByteCount(Base()) <= EpcPayload.MaxBytes);
	}

	[Fact]
	public void RefusesAPayload_ThatExceedsTheByteLimit()
	{
		Assert.Null(
			EpcPayload.Build(
				new string('à', 70),
				"IT60X0542811101000000123456",
				42.5m,
				new string('à', 140)
			)
		);
	}

	[Fact]
	public void Truncates_RatherThanOverflowingTheCappedFields()
	{
		var lines = Base(holder: new string('A', 120), reference: new string('B', 200)).Split('\n');

		Assert.Equal(70, lines[5].Length);
		Assert.Equal(140, lines[10].Length);
	}

	[Theory]
	[InlineData(0)]
	[InlineData(-1)]
	[InlineData(1_000_000_000)]
	public void RefusesAnOutOfRangeAmount(decimal amount)
	{
		Assert.Null(
			EpcPayload.Build("Anna Rossi", "IT60X0542811101000000123456", amount, "PAYX7K29Q4M")
		);
	}

	[Theory]
	[InlineData("   ", "IT60X0542811101000000123456")]
	[InlineData("Anna Rossi", "   ")]
	public void RefusesAMissingHolderOrIban(string holder, string iban)
	{
		Assert.Null(EpcPayload.Build(holder, iban, 42.5m, "PAYX7K29Q4M"));
	}
}
