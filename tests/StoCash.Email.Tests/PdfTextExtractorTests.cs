namespace StoCash.Email.Tests;

public class PdfTextExtractorTests
{
	[Fact]
	public void TryExtractText_ReturnsTheTextLayer()
	{
		var pdfBytes = MinimalPdfBuilder.Create("Token PAYX7K29Q4M Amount 42.50 EUR");

		var text = PdfTextExtractor.TryExtractText(pdfBytes);

		Assert.NotNull(text);
		Assert.Contains("PAYX7K29Q4M", text);
	}

	[Fact]
	public void TryExtractText_ReturnsNull_ForBytesThatAreNotAPdf()
	{
		var text = PdfTextExtractor.TryExtractText("not a pdf"u8.ToArray());

		Assert.Null(text);
	}
}
