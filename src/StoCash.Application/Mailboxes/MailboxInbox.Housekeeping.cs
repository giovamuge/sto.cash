using System.Buffers;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using StoCash.Application.Messaging;

namespace StoCash.Application.Mailboxes;

/// <summary>What keeps the inbox to its retention, and how a message is recognised again.</summary>
public sealed partial class MailboxInbox
{
	/// <summary>
	/// Deletes what has outlived its retention and wipes the bodies that have
	/// outlived theirs. Reading an inbox hides expired entries and bodies
	/// regardless, so this is about not keeping them, not about not showing them.
	/// </summary>
	public async Task PurgeExpiredAsync(CancellationToken cancellationToken = default)
	{
		var now = timeProvider.GetUtcNow();
		await dbContext
			.InboxEntries.Where(entry => entry.ExpiresAt <= now)
			.ExecuteDeleteAsync(cancellationToken);

		await dbContext
			.InboxEntries.Where(entry => entry.BodyExpiresAt != null && entry.BodyExpiresAt <= now)
			.ExecuteUpdateAsync(
				setters =>
					setters
						.SetProperty(entry => entry.Body, (string?)null)
						.SetProperty(entry => entry.BodyExpiresAt, (DateTimeOffset?)null),
				cancellationToken
			);
	}

	/// <summary>
	/// Stable across retries of the same message, distinct between messages.
	/// Hashed so the key carries nothing readable from the message itself.
	/// </summary>
	private static string MessageKeyOf(EmailMessage message)
	{
		// The same bytes as hashing the encoded concatenation of the fields,
		// without building that string and its copy, each as large as the body.
		using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
		var encoder = Encoding.UTF8.GetEncoder();
		var bytes = ArrayPool<byte>.Shared.Rent(3 * KeyChunkChars);

		try
		{
			Append(
				hash,
				encoder,
				bytes,
				$"{message.From}\n{message.Subject}\n{message.ReceivedAt.UtcTicks}\n",
				flush: false
			);
			Append(hash, encoder, bytes, message.Body, flush: true);
			return Convert.ToHexString(hash.GetHashAndReset());
		}
		finally
		{
			ArrayPool<byte>.Shared.Return(bytes);
		}
	}

	private const int KeyChunkChars = 4096;

	private static void Append(
		IncrementalHash hash,
		Encoder encoder,
		byte[] bytes,
		string text,
		bool flush
	)
	{
		for (var start = 0; start < text.Length; start += KeyChunkChars)
		{
			var chunk = text.AsSpan(start, Math.Min(KeyChunkChars, text.Length - start));
			var last = flush && start + chunk.Length == text.Length;
			hash.AppendData(bytes.AsSpan(0, encoder.GetBytes(chunk, bytes, flush: last)));
		}
	}
}
