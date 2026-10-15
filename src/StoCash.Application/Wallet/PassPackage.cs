using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace StoCash.Application.Wallet;

/// <summary>
/// A .pkpass: a zip of pass.json, the images, the localized strings, a
/// manifest of every file's SHA-1, and the manifest's signature. Wallet
/// refuses a pass whose manifest does not match its files byte for byte, so
/// the hashes are taken of exactly the bytes written.
/// </summary>
public static class PassPackage
{
	public static byte[] Build(IReadOnlyDictionary<string, byte[]> files, Func<byte[], byte[]> sign)
	{
		var manifest = Manifest(files);

		using var buffer = new MemoryStream();
		using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
		{
			foreach (var (name, bytes) in files)
			{
				Add(zip, name, bytes);
			}
			Add(zip, "manifest.json", manifest);
			Add(zip, "signature", sign(manifest));
		}
		return buffer.ToArray();
	}

	/// <summary>{ "file": "sha1-hex", … }, written without reflection.</summary>
	internal static byte[] Manifest(IReadOnlyDictionary<string, byte[]> files)
	{
		using var buffer = new MemoryStream();
		using (var json = new Utf8JsonWriter(buffer))
		{
			json.WriteStartObject();
			foreach (var (name, bytes) in files)
			{
				json.WriteString(name, Convert.ToHexStringLower(SHA1.HashData(bytes)));
			}
			json.WriteEndObject();
		}
		return buffer.ToArray();
	}

	/// <summary>A pass.strings file: "KEY" = "value"; lines, UTF-16 as Wallet reads them.</summary>
	internal static byte[] Strings(IReadOnlyDictionary<string, string> entries)
	{
		var text = new StringBuilder();
		foreach (var (key, value) in entries)
		{
			text.Append('"')
				.Append(Escape(key))
				.Append("\" = \"")
				.Append(Escape(value))
				.Append("\";\n");
		}
		return [.. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes(text.ToString())];
	}

	private static string Escape(string text) =>
		text.Replace("\\", "\\\\", StringComparison.Ordinal)
			.Replace("\"", "\\\"", StringComparison.Ordinal);

	private static void Add(ZipArchive zip, string name, byte[] bytes)
	{
		using var stream = zip.CreateEntry(name, CompressionLevel.Optimal).Open();
		stream.Write(bytes);
	}
}
