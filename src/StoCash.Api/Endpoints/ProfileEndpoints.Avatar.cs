using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Hosting;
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
		PayeeProfileService service,
		CancellationToken cancellationToken
	)
	{
		var avatar = await service.GetOwnAvatarAsync(principal.RequireUserId(), cancellationToken);
		return avatar is null
			? TypedResults.NotFound()
			: TypedResults.File(avatar.Content, avatar.ContentType, lastModified: avatar.UpdatedAt);
	}

	private static async Task<IResult> SetAvatarAsync(
		HttpRequest request,
		ClaimsPrincipal principal,
		PayeeProfileService service,
		CancellationToken cancellationToken
	)
	{
		if (
			await ReadLimitedAsync(request, ProfileAvatar.MaxBytes, cancellationToken)
			is not { } content
		)
		{
			return TypedResults.StatusCode(StatusCodes.Status413PayloadTooLarge);
		}

		return await service.SetAvatarAsync(
			principal.RequireUserId(),
			content,
			cancellationToken
		) switch
		{
			AvatarStatus.Saved => TypedResults.NoContent(),
			AvatarStatus.NoProfile => TypedResults.NotFound(),
			_ => ApiProblem.BadRequest(
				"invalid_image",
				"The picture could not be read as an image."
			),
		};
	}

	private static async Task<IResult> RemoveAvatarAsync(
		ClaimsPrincipal principal,
		PayeeProfileService service,
		CancellationToken cancellationToken
	) =>
		await service.RemoveAvatarAsync(principal.RequireUserId(), cancellationToken)
			? TypedResults.NoContent()
			: TypedResults.NotFound();

	/// <summary>The body, or null as soon as it passes <paramref name="limit"/> bytes.</summary>
	internal static async Task<byte[]?> ReadLimitedAsync(
		HttpRequest request,
		int limit,
		CancellationToken cancellationToken
	)
	{
		await using var body = await BoundedBody.ReadAsync(
			request,
			limit,
			initialCapacity: 0,
			hash: null,
			cancellationToken
		);
		return body?.ToArray();
	}
}
