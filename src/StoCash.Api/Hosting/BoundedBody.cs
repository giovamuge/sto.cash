using System.Buffers;
using System.Security.Cryptography;

namespace StoCash.Api.Hosting;

/// <summary>
/// Reads a request body into memory with a hard ceiling. The buffer grows with
/// what actually arrives: the caller's <c>Content-Length</c> is never trusted
/// to size anything, and the read stops the moment the limit is passed.
/// </summary>
internal static class BoundedBody
{
	private const int ChunkBytes = 81920;

	/// <param name="hash">Fed every byte as it is read, when the caller needs a digest of the body.</param>
	/// <returns>The body positioned at its start, or null once it passes <paramref name="limit"/> bytes.</returns>
	public static async Task<MemoryStream?> ReadAsync(
		HttpRequest request,
		long limit,
		int initialCapacity,
		IncrementalHash? hash,
		CancellationToken cancellationToken
	)
	{
		if (request.ContentLength > limit)
		{
			return null;
		}

		var content = new MemoryStream(initialCapacity);
		var chunk = ArrayPool<byte>.Shared.Rent(ChunkBytes);

		try
		{
			int read;
			while ((read = await request.Body.ReadAsync(chunk, cancellationToken)) > 0)
			{
				if (content.Length + read > limit)
				{
					await content.DisposeAsync();
					return null;
				}

				hash?.AppendData(chunk, 0, read);
				content.Write(chunk, 0, read);
			}
		}
		catch
		{
			await content.DisposeAsync();
			throw;
		}
		finally
		{
			ArrayPool<byte>.Shared.Return(chunk);
		}

		content.Position = 0;
		return content;
	}
}
