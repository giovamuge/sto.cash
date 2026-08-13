namespace StoCash.Domain.Tests;

public class PaymentLinkEventTests
{
	private static readonly DateTimeOffset Now = new(2026, 3, 14, 15, 9, 26, TimeSpan.Zero);

	[Fact]
	public void Record_CapturesWhatHappenedAndWhen()
	{
		var paymentId = Guid.NewGuid();

		var recorded = PaymentLinkEvent.Record(paymentId, PaymentLinkEventKind.Opened, Now);

		Assert.Equal(paymentId, recorded.PaymentId);
		Assert.Equal(PaymentLinkEventKind.Opened, recorded.Kind);
		Assert.Equal(Now, recorded.OccurredAt);
		Assert.Null(recorded.Method);
	}

	[Fact]
	public void Record_KeepsTheMethodOnASelection()
	{
		var recorded = PaymentLinkEvent.Record(
			Guid.NewGuid(),
			PaymentLinkEventKind.MethodSelected,
			Now,
			PaymentMethod.SepaTransfer
		);

		Assert.Equal(PaymentMethod.SepaTransfer, recorded.Method);
	}

	[Fact]
	public void Record_RefusesASelectionThatNamesNoMethod()
	{
		Assert.Throws<ArgumentException>(() =>
			PaymentLinkEvent.Record(Guid.NewGuid(), PaymentLinkEventKind.MethodSelected, Now)
		);
	}

	/// <summary>
	/// A method attached to "opened" would be noise the owner has to interpret,
	/// so it is dropped rather than stored.
	/// </summary>
	[Fact]
	public void Record_DropsAMethodOnAnyOtherKind()
	{
		var recorded = PaymentLinkEvent.Record(
			Guid.NewGuid(),
			PaymentLinkEventKind.Opened,
			Now,
			PaymentMethod.PayPal
		);

		Assert.Null(recorded.Method);
	}

	[Fact]
	public void Record_RequiresAPayment()
	{
		Assert.Throws<ArgumentException>(() =>
			PaymentLinkEvent.Record(Guid.Empty, PaymentLinkEventKind.Opened, Now)
		);
	}
}
