using MimeKit;

namespace StoCash.Benchmarks;

/// <summary>
/// A raw MIME message of a chosen size, the way the relay pushes it: a bank's
/// plain-text notification plus a PDF attachment that carries the weight.
/// Random bytes, so base64 has nothing to compress away and the size is what
/// it says.
/// </summary>
internal static class SampleRelayMessage
{
	public const string Sender = "noreply@intesasanpaolo.com";

	/// <summary>Headers, boundaries and the text part, before the attachment.</summary>
	private const int Overhead = 2_000;

	public static byte[] Create(int approximateBytes)
	{
		var builder = new BodyBuilder { TextBody = SampleNotifications.Realistic };

		// Base64 turns 57 bytes into a 76-character line plus its newline.
		var payload = new byte[Math.Max(0, (approximateBytes - Overhead) * 57 / 77)];
		new Random(42).NextBytes(payload);
		builder.Attachments.Add("contabile.pdf", payload, ContentType.Parse("application/pdf"));

		var message = new MimeMessage
		{
			Subject = "Bonifico in entrata",
			Date = SampleNotifications.ReceivedAt,
			Body = builder.ToMessageBody(),
		};
		message.From.Add(new MailboxAddress("Banca", Sender));
		message.To.Add(new MailboxAddress("", "customer@gmail.com"));

		using var stream = new MemoryStream();
		message.WriteTo(stream);
		return stream.ToArray();
	}
}
