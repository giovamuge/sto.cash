/**
 * The first path segment of every page the application itself serves.
 *
 * Public profile links live at the site root — sto.cash/mario — so the root
 * is shared between the console and every user's link. This list is how the
 * two are told apart: a single segment that is not one of these, and is
 * shaped like a slug, is a profile. The API refuses every one of these as a
 * slug, and a test fails if a folder is added under app/ without being listed
 * here or reserved there.
 */
export const APP_SEGMENTS: ReadonlySet<string> = new Set([
	"api",
	"auth",
	"banks",
	"email",
	"forgot-password",
	"inbox",
	"link",
	"mailboxes",
	"pay",
	"payments",
	"payout-methods",
	"reset-password",
	"review",
	"settings",
	"signin",
	"signup",
	"verify-email",
])

const SLUG = /^[A-Za-z0-9](?:[A-Za-z0-9-]{1,30})[A-Za-z0-9]$/

/** A payment code: sto.cash/{slug}/{code}, letters and digits only. */
const CODE = /^[A-Za-z0-9]{3,20}$/

/**
 * Whether a path is somebody's public profile — its picture, which the page's
 * <img> fetches without a session, or one of its payment code links — rather
 * than a console page.
 */
export function isProfilePath(pathname: string): boolean {
	const segments = pathname
		.split("/")
		.filter((segment) => segment.length > 0)
	const [first, second] = segments

	return (
		(segments.length === 1 ||
			(segments.length === 2 &&
				second !== undefined &&
				(second === "avatar" || CODE.test(second)))) &&
		first !== undefined &&
		!APP_SEGMENTS.has(first.toLowerCase()) &&
		SLUG.test(first)
	)
}
