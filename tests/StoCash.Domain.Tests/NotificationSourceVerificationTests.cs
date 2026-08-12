namespace StoCash.Domain.Tests;

public class NotificationSourceVerificationTests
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
	public void TryVerify_WithCorrectCode_TransitionsToConnected()
	{
		var source = CreateSource();

		var result = source.TryVerify("VRFYX7K29Q4M", Now);

		Assert.True(result);
		Assert.Equal(EmailConnectionState.Connected, source.State);
		Assert.Equal(Now, source.VerifiedAt);
	}

	[Fact]
	public void TryVerify_WithWrongCode_StaysPending()
	{
		var source = CreateSource();

		var result = source.TryVerify("VRFY00000000", Now);

		Assert.False(result);
		Assert.Equal(EmailConnectionState.Pending, source.State);
		Assert.Null(source.VerifiedAt);
	}

	[Fact]
	public void TryVerify_WhenAlreadyConnected_IsIdempotent()
	{
		var source = CreateSource();
		source.TryVerify("VRFYX7K29Q4M", Now);

		var result = source.TryVerify("VRFYX7K29Q4M", Now.AddMinutes(5));

		Assert.True(result);
		Assert.Equal(Now, source.VerifiedAt);
	}

	[Fact]
	public void RegenerateVerificationCode_ReplacesTheCode()
	{
		var source = CreateSource();

		source.RegenerateVerificationCode("VRFY00000000");

		Assert.False(source.TryVerify("VRFYX7K29Q4M", Now));
		Assert.True(source.TryVerify("VRFY00000000", Now));
	}
}
