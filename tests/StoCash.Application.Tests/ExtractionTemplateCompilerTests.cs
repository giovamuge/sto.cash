namespace StoCash.Application.Tests;

public class ExtractionTemplateCompilerTests
{
	[Fact]
	public void Compile_DerivesAmountLabel()
	{
		var labels = ExtractionTemplateCompiler.Compile("Importo: {{amount}}");

		Assert.Equal("Importo:", labels.AmountLabel);
		Assert.Null(labels.IbanLabel);
		Assert.Null(labels.TokenLabel);
	}

	[Fact]
	public void Compile_DerivesIbanLabel()
	{
		var labels = ExtractionTemplateCompiler.Compile("IBAN mittente: {{iban}}");

		Assert.Equal("IBAN mittente:", labels.IbanLabel);
	}

	[Fact]
	public void Compile_DerivesTokenLabel()
	{
		var labels = ExtractionTemplateCompiler.Compile("Causale: {{token}}");

		Assert.Equal("Causale:", labels.TokenLabel);
	}

	[Fact]
	public void Compile_DerivesDebtorLabel()
	{
		var labels = ExtractionTemplateCompiler.Compile("Ordinante: {{debtor}}");

		Assert.Equal("Ordinante:", labels.DebtorLabel);
	}

	[Fact]
	public void Compile_BoundsLabelToCurrentLine_IgnoringUnrelatedPrecedingParagraph()
	{
		var template = """
			Gentile cliente,

			La informiamo che il pagamento e' stato ricevuto sul suo conto con successo.

			Importo: {{amount}}
			IBAN mittente: {{iban}}
			Causale: {{token}}
			""";

		var labels = ExtractionTemplateCompiler.Compile(template);

		Assert.Equal("Importo:", labels.AmountLabel);
		Assert.Equal("IBAN mittente:", labels.IbanLabel);
		Assert.Equal("Causale:", labels.TokenLabel);
	}

	[Fact]
	public void Compile_MultiplePlaceholdersOnSameLine_EachGetsIndependentlyBoundedLabel()
	{
		var labels = ExtractionTemplateCompiler.Compile("Causale: {{token}} Importo: {{amount}}");

		Assert.Equal("Causale:", labels.TokenLabel);
		Assert.Equal("Importo:", labels.AmountLabel);
	}

	[Fact]
	public void Compile_PlaceholderWithNothingBeforeItOnItsLine_HasNullLabel()
	{
		var labels = ExtractionTemplateCompiler.Compile("{{amount}} EUR accreditati");

		Assert.Null(labels.AmountLabel);
	}

	[Fact]
	public void Compile_RejectsUnrecognizedPlaceholder()
	{
		var ex = Assert.Throws<ArgumentException>(() =>
			ExtractionTemplateCompiler.Compile("Nome: {{name}}\nImporto: {{amount}}")
		);

		Assert.Contains("{{name}}", ex.Message);
	}

	[Fact]
	public void Compile_RejectsTemplateWithNoRecognizedPlaceholders()
	{
		Assert.Throws<ArgumentException>(() =>
			ExtractionTemplateCompiler.Compile("Nessun placeholder qui.")
		);
	}
}
