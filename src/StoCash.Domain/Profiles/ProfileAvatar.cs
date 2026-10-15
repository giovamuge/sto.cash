namespace StoCash.Domain.Profiles;

/// <summary>
/// The picture on a public profile. Kept apart from <see cref="PayeeProfile"/>
/// so the bytes are read only when the picture itself is asked for, never with
/// every profile lookup.
///
/// Only JPEG and PNG, recognised by their first bytes rather than by what the
/// caller claims, and at most <see cref="MaxBytes"/>: the app scales a photo
/// down before sending it, so a larger body is not a photo it sent.
/// </summary>
public sealed class ProfileAvatar
{
	public const int MaxBytes = 512 * 1024;

	public Guid ProfileId { get; private set; }
	public byte[] Content { get; private set; } = [];
	public string ContentType { get; private set; } = string.Empty;
	public DateTimeOffset UpdatedAt { get; private set; }

	private ProfileAvatar() { }

	/// <summary>Null when the bytes are not a JPEG or PNG of an acceptable size.</summary>
	public static ProfileAvatar? Create(Guid profileId, byte[] content, DateTimeOffset now) =>
		TypeOf(content) is { } type
			? new ProfileAvatar
			{
				ProfileId = profileId,
				Content = content,
				ContentType = type,
				UpdatedAt = now,
			}
			: null;

	/// <summary>Replaces the picture; false, and nothing changed, when the bytes are not acceptable.</summary>
	public bool Replace(byte[] content, DateTimeOffset now)
	{
		if (TypeOf(content) is not { } type)
		{
			return false;
		}

		Content = content;
		ContentType = type;
		UpdatedAt = now;
		return true;
	}

	private static string? TypeOf(byte[] content)
	{
		if (content.Length is 0 or > MaxBytes)
		{
			return null;
		}

		ReadOnlySpan<byte> png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
		if (content.AsSpan().StartsWith(png))
		{
			return "image/png";
		}

		return content is [0xFF, 0xD8, 0xFF, ..] ? "image/jpeg" : null;
	}
}
