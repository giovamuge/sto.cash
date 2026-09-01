namespace StoCash.Email.Parsing.Semantic;

/// <summary>
/// Reads a labelled block of example phrasings, one per line. The corpora are
/// written as raw string blocks rather than string arrays because they are
/// edited as prose — adding a bank's wording should read like adding a line to
/// a list, not like editing code.
/// </summary>
internal static class PrototypeCorpus
{
	public static void Add<TLabel>(
		List<(TLabel Label, string Phrase)> into,
		TLabel label,
		string block
	)
		where TLabel : struct, Enum
	{
		foreach (var line in block.Split('\n'))
		{
			var phrase = line.Trim();
			if (phrase.Length > 0)
			{
				into.Add((label, phrase));
			}
		}
	}
}
