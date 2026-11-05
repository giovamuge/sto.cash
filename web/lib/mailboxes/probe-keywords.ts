/**
 * The words the owner's filter looks for, which the test mail then carries.
 * The limits are the API's own (ConnectedMailbox.MaxProbeKeywords and
 * MaxProbeKeywordLength); checked here so the owner is told before a round
 * trip. The phone's twin is ProbeKeywords.cs, tested with the same cases.
 */
export const PROBE_KEYWORD_LIMIT = { count: 5, length: 60 } as const

/** One phrase per line, each trimmed; blank lines dropped. */
export function readPhrases(
	text: string | null | undefined,
): string[] {
	return (text ?? "")
		.split(/\r?\n/)
		.map((line) => line.trim())
		.filter((line) => line.length > 0)
}

export type PhraseProblem = "required" | "tooLong"

/**
 * What is wrong with the phrases, if anything. `required` is for a filter by
 * words, which has nothing to look for without them; a filter by sender sends
 * none.
 */
export function checkPhrases(
	phrases: readonly string[],
	{ required }: { required: boolean },
): PhraseProblem | null {
	if (required && phrases.length === 0) {
		return "required"
	}

	return phrases.length > PROBE_KEYWORD_LIMIT.count ||
		phrases.some(
			(phrase) => phrase.length > PROBE_KEYWORD_LIMIT.length,
		)
		? "tooLong"
		: null
}
