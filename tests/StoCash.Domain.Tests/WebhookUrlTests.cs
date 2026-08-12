namespace StoCash.Domain.Tests;

public class WebhookUrlTests
{
	private static readonly Dictionary<string, string?> Values = new(
		StringComparer.OrdinalIgnoreCase
	)
	{
		["token"] = "PAYX7K29Q4M",
		["amount"] = "42.50",
		["paidAt"] = null,
	};

	[Theory]
	[InlineData("not-a-url")]
	[InlineData("/relative/only")]
	[InlineData("ftp://example.com/hook")]
	[InlineData("file:///etc/passwd")]
	[InlineData("")]
	public void Normalize_RejectsAnythingThatIsNotAnHttpUrl(string url)
	{
		Assert.Throws<ArgumentException>(() => WebhookUrl.Normalize(url, "url"));
	}

	[Fact]
	public void Normalize_KeepsPlaceholdersIntact()
	{
		const string Url = "https://example.com/paid?token={token}&secret=abc";

		Assert.Equal(Url, WebhookUrl.Normalize(Url, "url"));
	}

	[Fact]
	public void Expand_SubstitutesKnownPlaceholders()
	{
		var expanded = WebhookUrl.Expand(
			"https://example.com/paid?token={token}&amount={amount}",
			Values
		);

		Assert.Equal("https://example.com/paid?token=PAYX7K29Q4M&amount=42.50", expanded);
	}

	/// <summary>
	/// Anything the integrator put in the URL themselves — a shared secret in
	/// particular — has to survive untouched.
	/// </summary>
	[Fact]
	public void Expand_LeavesTheRestOfTheUrlAlone()
	{
		var expanded = WebhookUrl.Expand(
			"https://example.com/hook?secret=s3cr3t&t={token}",
			Values
		);

		Assert.Contains("secret=s3cr3t", expanded, StringComparison.Ordinal);
	}

	/// <summary>
	/// A raw value carrying an ampersand would inject a query parameter the
	/// receiver never expected — parameter smuggling against the integrator.
	/// </summary>
	[Fact]
	public void Expand_EncodesValuesSoTheyCannotInjectParameters()
	{
		var hostile = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
		{
			["token"] = "PAY123&admin=true",
		};

		var expanded = WebhookUrl.Expand("https://example.com/hook?t={token}", hostile);

		Assert.DoesNotContain("&admin=true", expanded, StringComparison.Ordinal);
		Assert.Contains("%26admin%3Dtrue", expanded, StringComparison.Ordinal);
	}

	[Fact]
	public void Expand_TreatsAMissingValueAsEmpty()
	{
		var expanded = WebhookUrl.Expand("https://example.com/hook?p={paidAt}", Values);

		Assert.Equal("https://example.com/hook?p=", expanded);
	}

	/// <summary>
	/// A typo left visible in the receiver's logs is far easier to diagnose
	/// than a parameter that silently arrives empty.
	/// </summary>
	[Fact]
	public void Expand_LeavesAnUnknownPlaceholderAsWritten()
	{
		var expanded = WebhookUrl.Expand("https://example.com/hook?t={tokne}", Values);

		Assert.Equal("https://example.com/hook?t={tokne}", expanded);
	}

	[Theory]
	[InlineData("https://example.com/hook")]
	[InlineData("https://example.com/hook?unclosed={token")]
	public void Expand_HandlesUrlsWithNothingToSubstitute(string url)
	{
		Assert.Equal(url, WebhookUrl.Expand(url, Values));
	}
}
