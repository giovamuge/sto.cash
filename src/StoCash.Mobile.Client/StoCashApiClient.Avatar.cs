using System.Net.Http.Headers;

namespace StoCash.Mobile.Client;

/// <summary>The profile picture: read, replaced, removed. The body is the image itself.</summary>
public sealed partial class StoCashApiClient
{
	/// <summary>The owner's picture, or null when there is none.</summary>
	public async Task<byte[]?> GetAvatarAsync(CancellationToken cancellationToken = default)
	{
		using var response = await SendAsync(
				HttpMethod.Get,
				"/profile/avatar",
				null,
				true,
				cancellationToken
			)
			.ConfigureAwait(false);
		if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
		{
			return null;
		}

		await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);
		return await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
	}

	/// <summary>A JPEG, already scaled down by the caller.</summary>
	public async Task SetAvatarAsync(byte[] jpeg, CancellationToken cancellationToken = default)
	{
		var content = new ByteArrayContent(jpeg);
		content.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
		using var response = await SendAsync(
				HttpMethod.Put,
				"/profile/avatar",
				content,
				true,
				cancellationToken
			)
			.ConfigureAwait(false);
		await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);
	}

	public async Task RemoveAvatarAsync(CancellationToken cancellationToken = default)
	{
		using var response = await SendAsync(
				HttpMethod.Delete,
				"/profile/avatar",
				null,
				true,
				cancellationToken
			)
			.ConfigureAwait(false);
		if (response.StatusCode != System.Net.HttpStatusCode.NotFound)
		{
			await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);
		}
	}
}
