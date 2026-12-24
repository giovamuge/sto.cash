using StoCash.Domain.Payments;

namespace StoCash.Domain.Tests;

public class PaymentReturnUrlTests
{
	private static readonly DateTimeOffset Now = new(2026, 12, 17, 10, 0, 0, TimeSpan.Zero);

	private static Payment Checkout(string? success, string? cancel)
	{
		var payment = Payment.Create(
			Guid.NewGuid(),
			20m,
			"EUR",
			"PAYX7K29Q4M",
			Now,
			TimeSpan.FromDays(3)
		);
		payment.AttachCollection(new PaymentCollection(SuccessUrl: success, CancelUrl: cancel));
		return payment;
	}

	[Fact]
	public void The_way_back_is_the_cancel_url_until_the_payment_is_paid()
	{
		var payment = Checkout("https://shop.example/thanks", "https://shop.example/cart");

		Assert.Equal("https://shop.example/cart", payment.ReturnUrl);

		payment.MarkPaidManually(Now);

		Assert.Equal("https://shop.example/thanks", payment.ReturnUrl);
	}

	[Fact]
	public void Without_return_urls_there_is_no_way_back()
	{
		var payment = Checkout(" ", null);

		Assert.Null(payment.SuccessUrl);
		Assert.Null(payment.ReturnUrl);
	}

	[Theory]
	[InlineData("/thanks")]
	[InlineData("javascript:alert(1)")]
	[InlineData("ftp://shop.example/")]
	public void Only_an_absolute_web_address_is_accepted(string url) =>
		Assert.Throws<ArgumentException>(() => Checkout(url, null));

	[Fact]
	public void An_overlong_return_url_is_refused() =>
		Assert.Throws<ArgumentException>(() =>
			Checkout(null, "https://shop.example/?q=" + new string('a', Payment.ReturnUrlMaxLength))
		);
}
