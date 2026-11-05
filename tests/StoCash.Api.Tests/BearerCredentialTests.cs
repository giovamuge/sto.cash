using StoCash.Api.Authentication;

namespace StoCash.Api.Tests;

public class BearerCredentialTests
{
	[Theory]
	[InlineData("Bearer abc123", "abc123")]
	[InlineData("bearer abc123", "abc123")]
	[InlineData("Bearer   abc123  ", "abc123")]
	public void Reads_the_credential_after_the_prefix(string header, string expected)
	{
		Assert.True(BearerCredential.TryRead(header, out var credential));
		Assert.Equal(expected, credential);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("Basic abc123")]
	[InlineData("Bearer ")]
	[InlineData("Bearer    ")]
	public void Refuses_anything_that_carries_no_bearer_credential(string? header)
	{
		Assert.False(BearerCredential.TryRead(header, out var credential));
		Assert.Equal(string.Empty, credential);
	}
}
