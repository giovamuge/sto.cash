using System.Collections.Frozen;
using System.Globalization;
using System.Text.Json;

namespace StoCash.Mobile.Client.Rules;

/// <summary>
/// The web console's own message catalogue — web/messages/it.json and en.json,
/// compiled in as resources rather than copied — so the phone says exactly
/// what the console says, in both languages, and a wording fixed once is fixed
/// in both.
///
/// Keys are the nested paths flattened with dots ("connect.forward.done").
/// Only the two ICU forms the catalogue uses are understood: "{name}"
/// placeholders and "{count, plural, one {…} other {…}}" with "#" for the
/// number. Anything unresolved renders as the key, the same visible failure
/// the web has.
/// </summary>
public sealed class MessageCatalog
{
	private static readonly Lazy<MessageCatalog> Italian = new(() => Load("it"));
	private static readonly Lazy<MessageCatalog> English = new(() => Load("en"));

	private readonly FrozenDictionary<string, string> _messages;

	private MessageCatalog(FrozenDictionary<string, string> messages) => _messages = messages;

	public int Count => _messages.Count;

	public IEnumerable<string> Keys => _messages.Keys;

	/// <summary>Italian for an Italian device, English for everything else.</summary>
	/// <summary>English for English, Italian otherwise — the web console's default.</summary>
	public static MessageCatalog For(CultureInfo culture) =>
		culture.TwoLetterISOLanguageName == "en" ? English.Value : Italian.Value;

	public static MessageCatalog Language(string code) =>
		code == "it" ? Italian.Value : English.Value;

	public bool Has(string key) => _messages.ContainsKey(key);

	public string Get(string key, params ReadOnlySpan<(string Name, object Value)> values)
	{
		if (!_messages.TryGetValue(key, out var template))
		{
			return key;
		}

		return values.Length == 0 && !template.Contains('{', StringComparison.Ordinal)
			? template
			: MessageFormat.Apply(template, values);
	}

	private static MessageCatalog Load(string language)
	{
		using var stream =
			typeof(MessageCatalog).Assembly.GetManifestResourceStream(
				$"StoCash.Mobile.Client.messages.{language}.json"
			) ?? throw new InvalidOperationException($"The {language} catalogue is not embedded.");
		using var document = JsonDocument.Parse(stream);

		var messages = new Dictionary<string, string>(StringComparer.Ordinal);
		Flatten(document.RootElement, "", messages);
		return new MessageCatalog(messages.ToFrozenDictionary(StringComparer.Ordinal));
	}

	private static void Flatten(JsonElement element, string prefix, Dictionary<string, string> into)
	{
		foreach (var property in element.EnumerateObject())
		{
			var key = prefix.Length == 0 ? property.Name : $"{prefix}.{property.Name}";
			if (property.Value.ValueKind == JsonValueKind.Object)
			{
				Flatten(property.Value, key, into);
			}
			else if (property.Value.ValueKind == JsonValueKind.String)
			{
				into[key] = property.Value.GetString() ?? string.Empty;
			}
		}
	}
}
