using BenchmarkDotNet.Attributes;
using MimeKit;

namespace StoCash.Benchmarks;

/// <summary>
/// Reading the text layer of a one-page contabile — the attachment many banks
/// put the causale in, and by the old README's own account the most expensive
/// step of ingestion. The second benchmark adds what the receivers actually
/// call: finding the PDF part and decoding it before extracting.
///
/// A hand-built single-page PDF with a text layer. Real bank PDFs carry fonts
/// and a logo, so the absolute figure is a floor.
/// </summary>
[MemoryDiagnoser]
public class PdfBenchmarks
{
	private byte[] _pdf = [];
	private MimeMessage _mime = null!;

	[GlobalSetup]
	public void Setup()
	{
		_pdf = MinimalPdfBuilder.Create(SampleNotifications.AttachmentText.ReplaceLineEndings(" "));

		var builder = new BodyBuilder { TextBody = SampleNotifications.Realistic };
		builder.Attachments.Add("contabile.pdf", _pdf, ContentType.Parse("application/pdf"));
		_mime = new MimeMessage { Body = builder.ToMessageBody() };
	}

	[Benchmark(Baseline = true, Description = "PdfTextExtractor, one-page contabile")]
	public string? Extract() => PdfTextExtractor.TryExtractText(_pdf);

	[Benchmark(Description = "PdfAttachmentText: find the part, decode, extract")]
	public Task<(IReadOnlyList<string> Texts, int Unreadable)> FromMime() =>
		PdfAttachmentText.ExtractAsync(_mime, CancellationToken.None);
}
