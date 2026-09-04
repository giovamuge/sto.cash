/**
 * Stands in for the `server-only` package under Vitest.
 *
 * That package exists to fail the build if a server module is imported into a
 * client bundle. There is no client bundle in a Node test run, and the real
 * package is not resolvable outside Next's own resolver — so importing any
 * module that guards itself with it (lib/session, and everything reading the
 * session cookie name from it) would fail before a single assertion ran.
 */
export {}
