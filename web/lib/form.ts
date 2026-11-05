/**
 * What every server action does with a submitted form: read a field as text
 * and report back to the form that sent it.
 */

/**
 * What a form action reports: nothing on success (the page revalidates or
 * redirects), a message *key* on failure — absolute, from the root of the
 * catalogue, resolved by FormError.
 */
export type FormState = { error?: string }

/** A submitted field as trimmed text; undefined when absent or blank. */
export function text(value: FormDataEntryValue | null) {
	const trimmed = typeof value === "string" ? value.trim() : ""
	return trimmed.length > 0 ? trimmed : undefined
}
