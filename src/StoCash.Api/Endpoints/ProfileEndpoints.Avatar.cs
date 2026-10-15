using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Application.Profiles;
using StoCash.Domain.Profiles;

namespace StoCash.Api.Endpoints;

/// <summary>
/// The profile picture, as the owner manages it. The body is the image itself
/// (image/jpeg or image/png); its type is read from its bytes, not trusted
/// from the header, and anything larger than the limit is refused before it
/// is read in full.
/// </summary>
public static partial class ProfileEndpoints
{
	private static async Task<IResult> GetAvatarAsync(
		ClaimsPrincipal principal,
		PayeeProfileService service
	)
	{
		var avatar = await service.GetOwnAvatarAsync(principal.RequireUserId());
		return avatar is null
			? TypedResults.NotFound()
			: TypedResults.File(avatar.Content, avatar.ContentType, lastModified: avatar.UpdatedAt);
	}

	private static async Task<IResult> SetAvatarAsync(
		HttpRequest request,
		ClaimsPrincipal principal,
		PayeeProfileService service
	)
	{
		if (await ReadLimitedAsync(request, ProfileAvatar.MaxBytes) is not { } content)
		{
			return TypedResults.StatusCode(StatusCodes.Status413PayloadTooLarge);
		}

		return await service.SetAvatarAsync(principal.RequireUserId(), content) switch
		{
			AvatarStatus.Saved => TypedResults.NoContent(),
			AvatarStatus.NoProfile => TypedResults.NotFound(),
			_ => TypedResults.BadRequest(new { error = "invalid_image" }),
		};
	}

	private static async Task<IResult> RemoveAvatarAsync(
		ClaimsPrincipal principal,
		PayeeProfileService service
	) =>
		await service.RemoveAvatarAsync(principal.RequireUserId())
			? TypedResults.NoContent()
			: TypedResults.NotFound();

	/// <summary>The body, or null as soon as it passes <paramref name="limit"/> bytes.</summary>
	internal static async Task<byte[]?> ReadLimitedAsync(HttpRequest request, int limit)
	{
		if (request.ContentLength > limit)
		{
			return null;
		}

		using var buffer = new MemoryStream();
		var chunk = new byte[16 * 1024];
		int read;
		while ((read = await request.Body.ReadAsync(chunk)) > 0)
		{
			if (buffer.Length + read > limit)
			{
				return null;
			}
			buffer.Write(chunk, 0, read);
		}
		return buffer.ToArray();
	}
}
