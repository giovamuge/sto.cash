import type { NextConfig } from "next"
import createNextIntlPlugin from "next-intl/plugin"

const withNextIntl = createNextIntlPlugin("./i18n/request.ts")

const nextConfig: NextConfig = {
	// Standalone emits a self-contained server carrying only the production
	// dependencies actually reached. That is the difference between a ~1GB
	// image and a small one, which is what makes this deployable beside the
	// API on a VPS with very little memory.
	output: "standalone",

	// Doubling every render and effect is a development aid. Production is
	// where it costs nothing, so that is where it stays on.
	reactStrictMode: process.env.NODE_ENV === "production",

	// React Compiler auto-memoizes components and hooks at build time. This is
	// the React 19 answer to "avoid unnecessary re-renders": it does what hand
	// written useMemo/useCallback would, everywhere, and keeps doing it for
	// code written later. Adding those hooks by hand on top would be noise the
	// compiler already handles — and in the wrong places, cost.
	reactCompiler: true,

	poweredByHeader: false,
}

export default withNextIntl(nextConfig)
