using BenchmarkDotNet.Attributes;
using StoCash.Application.NotificationSources;

namespace StoCash.Benchmarks;

/// <summary>
/// Parsing with what an owner configures: a source carrying its own labels and
/// two extraction templates, for a bank whose wording the built-in patterns do
/// not know.
///
/// The message is worded so that nothing generic matches it — "Totale
/// accreditato", "Mittente del bonifico" — and only the second template reads
/// it, after the first fails: the several-variants case the pooling exists for.
/// What that adds over the generic parse is two things the pipeline does for
/// every message: compile each template's labels again
/// (<c>ExtractionTemplateCompiler.Compile</c>), and run label regexes built at
/// runtime from owner configuration, which are cached after their first use.
/// The last benchmark is that first use, which a worker that starts fresh on
/// every tick pays once per distinct label.
/// </summary>
[MemoryDiagnoser]
public class ConfiguredParsingBenchmarks
{
	private const string Body = """
		Gentile cliente,

		abbiamo accreditato un bonifico sul suo conto.

		Totale accreditato: 42,50 EUR
		IBAN ordinante: IT60 X054 2811 1010 0000 0123 456
		Mittente del bonifico: Mario Rossi
		Riferimento: PAYX7K29Q4M

		Saldo disponibile aggiornato: 2.480,00 EUR
		""";

	private static readonly string[] TemplateBodies =
	[
		"Importo bonifico istantaneo: {{amount}}\nIBAN: {{iban}}\nOrdinante: {{debtor}}\nCausale: {{token}}",
		"Totale accreditato: {{amount}}\nIBAN ordinante: {{iban}}\nMittente del bonifico: {{debtor}}\nRiferimento: {{token}}",
	];

	private const int CachedLabels = 512;
	private const int UnseenLabels = 1024;

	private readonly DeterministicEmailParser _parser = new();
	private SemanticEmailParser _semantic = null!;
	private EmailMessage _message = null!;
	private NotificationSource _source = null!;
	private IReadOnlyList<ExtractionTemplate> _templates = [];
	private NotificationSourceMatch _match = NotificationSourceMatch.None;
	private IReadOnlyList<string>[] _unseen = [];
	private int _next;

	internal DeterministicEmailParser Parser => _parser;
	internal EmailMessage Message => _message;
	internal NotificationSource Source => _source;
	internal IReadOnlyList<ExtractionTemplate> Templates => _templates;

	[GlobalSetup]
	public void Setup()
	{
		var options = TestOptions.SemanticParsing();
		_semantic = new SemanticEmailParser(_parser, new TransactionInterpreter(options), options);
		_message = SampleNotifications.Message(Body);

		var now = SampleNotifications.ReceivedAt;
		_source = NotificationSource.Create(
			Guid.NewGuid(),
			Guid.NewGuid(),
			"Intesa Sanpaolo",
			"@intesasanpaolo.com",
			FilterFormat.Manual,
			now,
			amountLabel: "Importo accreditato",
			ibanLabel: "Conto ordinante",
			debtorLabel: "Disposto da"
		);
		_templates =
		[
			ExtractionTemplate.Create(_source.Id, "Istantaneo", TemplateBodies[0], now),
			ExtractionTemplate.Create(_source.Id, "Ordinario", TemplateBodies[1], now),
		];

		// The matcher caches up to 512 label patterns and builds any further
		// one on every call. So: first let the labels the benchmarks above rely
		// on get cached, then fill the rest, so that every label below is a
		// guaranteed miss and the ones above stay hits.
		// Compiled once per cycle in production (NotificationSourceScope), so
		// the parse benchmarks below take the compiled match as given.
		_match = NotificationSourceMatch.Of(_source, _templates);
		_parser.Parse(_message, _match);
		EmailFieldMatcher.MatchAmount(Body, CachedLabel);
		for (var index = 0; index < CachedLabels; index++)
		{
			EmailFieldMatcher.MatchAmount(Body, [$"Etichetta {index}"]);
		}

		_unseen = Enumerable
			.Range(0, UnseenLabels)
			.Select(index => (IReadOnlyList<string>)[$"Mai vista {index}"])
			.ToArray();
	}

	[Benchmark(Baseline = true, Description = "generic patterns only (no source)")]
	public PaymentNotification? Generic() => _parser.Parse(_message);

	[Benchmark(Description = "source labels + two templates")]
	public PaymentNotification? Configured() => _parser.Parse(_message, _match);

	[Benchmark(Description = "hybrid, source labels + two templates")]
	public PaymentNotification? HybridConfigured() =>
		_semantic.Parse(_message, _match);

	[Benchmark(Description = "compile both templates (once per source per cycle)")]
	public CompiledTemplateLabels CompileTemplates()
	{
		ExtractionTemplateCompiler.Compile(_templates[0].BodyText);
		return ExtractionTemplateCompiler.Compile(_templates[1].BodyText);
	}

	[Benchmark(Description = "one label regex, cached")]
	public bool LabelCached() => EmailFieldMatcher.MatchAmount(Body, CachedLabel).Success;

	[Benchmark(Description = "one label regex, first sight (built on the call)")]
	public bool LabelFirstSight() =>
		EmailFieldMatcher.MatchAmount(Body, _unseen[_next++ % UnseenLabels]).Success;

	private static readonly IReadOnlyList<string> CachedLabel = ["Totale accreditato"];
}
