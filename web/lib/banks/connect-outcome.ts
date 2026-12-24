/** How a trip to the bank's consent screen can end, as the API reports it. */
const OUTCOMES = [
	"connected",
	"declined",
	"rejected",
	"invalid_state",
	"not_configured",
] as const

export type BankOutcome = (typeof OUTCOMES)[number]

/** The outcome a URL or a response names, or undefined for anything else. */
export const bankOutcome = (
	value: unknown,
): BankOutcome | undefined =>
	OUTCOMES.find((outcome) => outcome === value)
