using StoCash.Domain.Payments;

namespace StoCash.Domain.Tests;

public class PaymentMetadataTests
{
	[Fact]
	public void Nothing_to_store_is_null()
	{
		Assert.Null(PaymentMetadata.Normalize(null, "m"));
		Assert.Null(PaymentMetadata.Normalize(new Dictionary<string, string>(), "m"));
	}

	[Fact]
	public void Keys_come_back_in_a_stable_order()
	{
		var stored = PaymentMetadata.Normalize(
			new Dictionary<string, string> { ["b"] = "2", ["a"] = "1" },
			"m"
		)!;

		Assert.Equal(["a", "b"], stored.Keys);
	}

	[Theory]
	[InlineData("")]
	[InlineData("with space")]
	[InlineData("a/b")]
	[InlineData("k12345678901234567890123456789012345678901")]
	public void A_malformed_key_is_refused(string key) =>
		Assert.Throws<ArgumentException>(() =>
			PaymentMetadata.Normalize(new Dictionary<string, string> { [key] = "v" }, "m")
		);

	[Fact]
	public void Too_many_keys_or_a_value_too_long_is_refused()
	{
		var many = Enumerable.Range(0, 21).ToDictionary(i => $"k{i}", i => "v");

		Assert.Throws<ArgumentException>(() => PaymentMetadata.Normalize(many, "m"));
		Assert.Throws<ArgumentException>(() =>
			PaymentMetadata.Normalize(
				new Dictionary<string, string> { ["k"] = new string('x', 501) },
				"m"
			)
		);
		Assert.Throws<ArgumentException>(() =>
			PaymentMetadata.Normalize(new Dictionary<string, string> { ["k"] = "a\nb" }, "m")
		);
	}

	[Fact]
	public void An_idempotency_key_is_printable_and_bounded()
	{
		var payment = Payment.Create(
			Guid.NewGuid(),
			10m,
			"EUR",
			"PAYX7K29Q4M",
			DateTimeOffset.UnixEpoch,
			TimeSpan.FromDays(1)
		);

		Assert.Throws<ArgumentException>(() => payment.RecordIdempotency("a\tb", "f"));
		Assert.Throws<ArgumentException>(() =>
			payment.RecordIdempotency(new string('k', 256), "f")
		);
		payment.RecordIdempotency("order-1", "abc");
		Assert.True(payment.IsSameRequest("abc"));
		Assert.False(payment.IsSameRequest("abd"));
	}
}
