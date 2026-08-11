namespace StoCash.Domain.Tests;

public class ExtractionTemplateTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	[Fact]
	public void Create_PersistsFields()
	{
		var sourceId = Guid.NewGuid();

		var template = ExtractionTemplate.Create(
			sourceId,
			"Bonifico istantaneo",
			"Importo: {{amount}}",
			Now
		);

		Assert.Equal(sourceId, template.NotificationSourceId);
		Assert.Equal("Bonifico istantaneo", template.Name);
		Assert.Equal("Importo: {{amount}}", template.BodyText);
		Assert.Equal(Now, template.CreatedAt);
	}

	[Fact]
	public void Create_TrimsName()
	{
		var template = ExtractionTemplate.Create(
			Guid.NewGuid(),
			"  Bonifico SEPA  ",
			"IBAN: {{iban}}",
			Now
		);

		Assert.Equal("Bonifico SEPA", template.Name);
	}

	[Theory]
	[InlineData("")]
	[InlineData("   ")]
	public void Create_RejectsBlankName(string name)
	{
		Assert.Throws<ArgumentException>(() =>
			ExtractionTemplate.Create(Guid.NewGuid(), name, "Importo: {{amount}}", Now)
		);
	}

	[Theory]
	[InlineData("")]
	[InlineData("   ")]
	public void Create_RejectsBlankBodyText(string bodyText)
	{
		Assert.Throws<ArgumentException>(() =>
			ExtractionTemplate.Create(Guid.NewGuid(), "Bonifico", bodyText, Now)
		);
	}

	[Fact]
	public void Create_RejectsBodyTextOverMaxLength()
	{
		var bodyText = new string('a', 4001);

		Assert.Throws<ArgumentException>(() =>
			ExtractionTemplate.Create(Guid.NewGuid(), "Bonifico", bodyText, Now)
		);
	}
}
