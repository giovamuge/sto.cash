/**
 * What a link name can contain, applied as the owner types rather than after:
 * "Mario Rossì" becomes mario-rossi. Whether the result is allowed (length,
 * reserved routes) is the API's call.
 *
 * The phone's twin is LinkSlug.cs (StoCash.Mobile.Client/Rules), tested with
 * the same cases. Both strip every non-spacing mark, not only the combining
 * accents of Latin text.
 */

const MAX_LENGTH = 32

/**
 * The name as typed so far. A trailing separator is kept — "mario " is on its
 * way to "mario-rossi", and dropping the dash would glue the next word on.
 */
export function toSlug(value: string): string {
	return value
		.normalize("NFD")
		.replace(/\p{Mn}/gu, "")
		.toLowerCase()
		.replace(/[^a-z0-9]+/g, "-")
		.replace(/^-+/, "")
		.slice(0, MAX_LENGTH)
}

/** The name as it will be saved: no separator left hanging at the end. */
export function finalSlug(value: string): string {
	return toSlug(value).replace(/-+$/, "")
}
