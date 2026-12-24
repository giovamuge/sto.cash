import type { NextConfig } from "next"
import createNextIntlPlugin from "next-intl/plugin"

const withNextIntl = createNextIntlPlugin("./i18n/request.ts")

const nextConfig: NextConfig = {
	// Standalone emits a self-contained server carrying only the production
	// dependencies actually reached. That is the difference between a ~1GB
	// image and a small one, which is what makes this deployable beside the
	// API on a VPS with very little memory.
	output: "standalone",

	// StrictMode only acts in development, doubling renders and effects to
	// surface impure code; production ignores it.
	reactStrictMode: true,

	// React Compiler auto-memoizes components and hooks at build time. This is
	// the React 19 answer to "avoid unnecessary re-renders": it does what hand
	// written useMemo/useCallback would, everywhere, and keeps doing it for
	// code written later. Adding those hooks by hand on top would be noise the
	// compiler already handles — and in the wrong places, cost.
	reactCompiler: true,

	poweredByHeader: false,

	// Links already sent. Banks are part of the account they report on now;
	// the connected emails are part of the inbox. A query string is carried
	// over by Next. Two paths are not here: /banks/connect works out the mailbox
	// of a source through the API, so it stays a page, and /banks/callback is
	// where a bank sends the owner back after the consent.
	async redirects() {
		return [
			{
				source: "/banks",
				destination: "/payout-methods",
				permanent: false,
			},
			{
				source: "/banks/:path((?!(?:connect|callback)$).*)",
				destination: "/payout-methods",
				permanent: false,
			},
			{
				source: "/email",
				destination: "/inbox",
				permanent: false,
			},
			// Verification links sent before they pointed at the page.
			{
				source: "/auth/verify-email",
				destination: "/verify-email",
				permanent: false,
			},
			{
				source: "/email/:path*",
				destination: "/inbox/:path*",
				permanent: false,
			},
		]
	},
}

export default withNextIntl(nextConfig)
