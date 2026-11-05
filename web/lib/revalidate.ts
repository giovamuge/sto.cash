import { revalidatePath } from "next/cache"

/**
 * What a server action changed. Each area knows the views that show it, so an
 * action says what it did and not which pages happen to display the result.
 */
export type ViewArea =
	| "payments"
	| "accounts"
	| "mailboxes"
	| "profile"
	| "settings"

type View = { path: string; type?: "page" | "layout" }

/**
 * The console layout: the sidebar counters (GET /me/summary) and, below it,
 * the Home. Every change refreshes it, because every area is counted there.
 */
const CONSOLE: View = { path: "/", type: "layout" }

const VIEWS: Record<ViewArea, readonly View[]> = {
	// A layout covers the list, the detail, the wizard and recurring requests.
	payments: [
		{ path: "/payments", type: "layout" },
		{ path: "/review" },
	],
	// The wizard offers the first account inline, the link page picks from
	// them and settings previews them.
	accounts: [
		{ path: "/payout-methods", type: "layout" },
		{ path: "/payments", type: "layout" },
		{ path: "/link" },
		{ path: "/settings" },
	],
	// An account shows its detection, so the accounts follow the mailboxes.
	mailboxes: [
		{ path: "/inbox", type: "layout" },
		{ path: "/payout-methods", type: "layout" },
	],
	profile: [{ path: "/link" }],
	settings: [{ path: "/settings" }],
}

/** The views a change to these areas affects, console first, no repeats. */
export function viewsFor(areas: readonly ViewArea[]): View[] {
	const seen = new Set<string>()
	const views: View[] = []

	for (const view of [CONSOLE, ...areas.flatMap((a) => VIEWS[a])]) {
		const key = `${view.path}|${view.type ?? ""}`
		if (!seen.has(key)) {
			seen.add(key)
			views.push(view)
		}
	}

	return views
}

/** Refreshes everything that shows a change. Always includes the console. */
export function revalidateViews(...areas: ViewArea[]) {
	for (const { path, type } of viewsFor(areas)) {
		revalidatePath(path, type)
	}
}
