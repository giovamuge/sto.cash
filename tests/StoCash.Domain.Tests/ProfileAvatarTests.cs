using StoCash.Domain.Profiles;

namespace StoCash.Domain.Tests;

public class ProfileAvatarTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
	private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];
	private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];

	[Fact]
	public void A_png_or_jpeg_is_recognised_by_its_bytes()
	{
		Assert.Equal("image/png", ProfileAvatar.Create(Guid.NewGuid(), Png, Now)!.ContentType);
		Assert.Equal("image/jpeg", ProfileAvatar.Create(Guid.NewGuid(), Jpeg, Now)!.ContentType);
	}

	[Theory]
	[InlineData(new byte[] { })]
	[InlineData(new byte[] { 0x47, 0x49, 0x46, 0x38, 0x39, 0x61 })] // GIF
	[InlineData(new byte[] { 0x3C, 0x73, 0x76, 0x67 })] // "<svg"
	public void Anything_else_is_refused(byte[] content) =>
		Assert.Null(ProfileAvatar.Create(Guid.NewGuid(), content, Now));

	[Fact]
	public void A_picture_over_the_limit_is_refused()
	{
		var big = new byte[ProfileAvatar.MaxBytes + 1];
		Jpeg.CopyTo(big, 0);

		Assert.Null(ProfileAvatar.Create(Guid.NewGuid(), big, Now));
	}

	[Fact]
	public void A_refused_replacement_leaves_the_picture_as_it_was()
	{
		var avatar = ProfileAvatar.Create(Guid.NewGuid(), Png, Now)!;

		Assert.False(avatar.Replace([1, 2, 3], Now.AddDays(1)));
		Assert.Equal("image/png", avatar.ContentType);
		Assert.Equal(Now, avatar.UpdatedAt);
	}
}
