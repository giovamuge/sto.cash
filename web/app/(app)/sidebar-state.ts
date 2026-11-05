/**
 * The sidebar's open/closed choice lives in a cookie, not in client state, so
 * the server renders the right width on the first byte and the page never
 * jumps. The cookie holds `closed`; anything else (or nothing) means open.
 */
export const SIDEBAR_COOKIE = "stocash_sidebar"
export const SIDEBAR_CLOSED = "closed"
