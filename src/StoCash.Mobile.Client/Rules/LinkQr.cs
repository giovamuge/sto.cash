using QRCoder;

namespace StoCash.Mobile.Client.Rules;

/// <summary>
/// A link as a QR code, for the payer standing in front of the owner — the
/// same use as the console's share panel. Error correction M, like the
/// console: read off a phone screen at an angle, without the size of Q or H.
/// </summary>
public static class LinkQr
{
	/// <summary>PNG bytes, ink on paper, a quiet zone of one module.</summary>
	public static byte[] Png(string link)
	{
		using var generator = new QRCodeGenerator();
		using var data = generator.CreateQrCode(link, QRCodeGenerator.ECCLevel.M);
		var png = new PngByteQRCode(data);
		return png.GetGraphic(12, [0x2b, 0x1d, 0x12], [0xff, 0xfb, 0xf3], drawQuietZones: true);
	}
}
