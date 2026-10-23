using System.Buffers;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Email.Inbound;

namespace StoCash.Api.Endpoints;

/// <summary>
/// Where the inbound relay — the Cloudflare Email Worker in deploy/cloudflare,
/// sitting behind the catch-all on the ingest domain — pushes each message.
///
/// Anonymous, because the caller is not an account: it is authenticated by the
/// HMAC it sends (<see cref="RelaySignature"/>), which covers the envelope
/// recipient and every byte of the message. Nothing is read from the body
/// before that check passes. Not rate limited per address: every request comes
/// from the relay's own network, and a caller without the secret is refused
/// for the price of one hash.
///
/// Once signed, a message is always accepted, even for an address nobody
/// holds, and then discarded — the redesign's rule for the catch-all (§2.4):
/// refusing it risks the relay bouncing it, and a bounce can get a real
/// customer's Gmail forwarding switched off.
/// </summary>
public static class InboundEmailEndpoints
{
	/// <summary>The relay's own limit on an inbound message.</summary>
	public const long MaxMessageBytes = 25L * 1024 * 1024;

	public const string RecipientHeader = "X-StoCash-Recipient";
	public const string TimestampHeader = "X-StoCash-Timestamp";
	public const string SignatureHeader = "X-StoCash-Signature";

	public static IEndpointRouteBuilder MapInboundEmailEndpoints(this IEndpointRouteBuilder app)
	{
		app.MapPost("/inbound/email", ReceiveAsync).WithTags("Inbound").AllowAnonymous();

		return app;
	}

	private static async Task<IResult> ReceiveAsync(
		HttpRequest request,
		RelayedEmailReceiver receiver,
		IOptions<IngestOptions> options,
		TimeProvider timeProvider,
		CancellationToken cancellationToken
	)
	{
		var secret = options.Value.RelaySecret;
		if (secret.Length == 0)
		{
			return TypedResults.NotFound();
		}

		if (request.ContentLength > MaxMessageBytes)
		{
			return TypedResults.StatusCode(StatusCodes.Status413PayloadTooLarge);
		}

		if (
			request.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>() is
			{ IsReadOnly: false } limit
		)
		{
			limit.MaxRequestBodySize = MaxMessageBytes;
		}

		using var body = await BufferAsync(request, cancellationToken);
		if (body.Content is not { } content)
		{
			return TypedResults.StatusCode(StatusCodes.Status413PayloadTooLarge);
		}

		var recipient = request.Headers[RecipientHeader].ToString();
		var check = RelaySignature.Verify(
			secret,
			request.Headers[TimestampHeader].ToString(),
			recipient,
			body.Digest,
			request.Headers[SignatureHeader].ToString(),
			timeProvider.GetUtcNow()
		);

		if (check != RelaySignatureCheck.Valid)
		{
			return TypedResults.Unauthorized();
		}

		try
		{
			await receiver.ReceiveAsync(content, recipient, cancellationToken);
		}
		catch (FormatException)
		{
			// Signed but not MIME: the relay keeps it (see the Worker's
			// fallback) rather than it being silently lost here.
			return TypedResults.UnprocessableEntity();
		}

		return TypedResults.Accepted((string?)null);
	}

	/// <summary>
	/// Reads the body once, hashing as it goes, so the signature can be
	/// checked before anything parses it. Pooled read buffer; the message
	/// itself has to be held whole, since MIME is parsed only once it is known
	/// to be genuine.
	/// </summary>
	private static async Task<BufferedBody> BufferAsync(
		HttpRequest request,
		CancellationToken cancellationToken
	)
	{
		using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
		var content = new MemoryStream((int)Math.Min(request.ContentLength ?? 0, MaxMessageBytes));
		var buffer = ArrayPool<byte>.Shared.Rent(81920);

		try
		{
			int read;
			while ((read = await request.Body.ReadAsync(buffer, cancellationToken)) > 0)
			{
				if (content.Length + read > MaxMessageBytes)
				{
					await content.DisposeAsync();
					return new BufferedBody(null, string.Empty);
				}

				hash.AppendData(buffer, 0, read);
				content.Write(buffer, 0, read);
			}
		}
		finally
		{
			ArrayPool<byte>.Shared.Return(buffer);
		}

		content.Position = 0;
		return new BufferedBody(content, RelaySignature.BodyDigest(hash.GetHashAndReset()));
	}

	private readonly record struct BufferedBody(MemoryStream? Content, string Digest) : IDisposable
	{
		public void Dispose() => Content?.Dispose();
	}
}
