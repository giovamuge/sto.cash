import { defineConfig } from "vitest/config"

export default defineConfig({
	test: {
		// Node, not jsdom: what is worth testing here is pure logic — the
		// redirect guard, the bank catalog, message parity. The components
		// render on the server and are covered end to end by the API's own
		// suite plus the Postman run.
		environment: "node",
		include: ["**/*.test.ts"],
		exclude: ["node_modules/**", ".next/**"],
	},
	resolve: {
		alias: {
			"@": import.meta.dirname,
			// See test/server-only.ts: the real package is only resolvable
			// through Next's bundler, and the modules under test import it.
			"server-only": `${import.meta.dirname}/test/server-only.ts`,
		},
	},
})
