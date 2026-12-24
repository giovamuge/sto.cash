import { defineConfig, devices } from "@playwright/test"

/**
 * The whole product, nothing mocked but the bank: a production build of the
 * console against a real API. Started by scripts/live.sh, which owns the API,
 * its throwaway database and the addresses below.
 */
export default defineConfig({
	testDir: "e2e-live",
	workers: 1,
	reporter: "list",
	use: {
		...devices["Desktop Chrome"],
		baseURL: process.env.LIVE_WEB_URL,
		locale: "it-IT",
		timezoneId: "Europe/Rome",
		trace: "retain-on-failure",
	},
	webServer: {
		command: `npx next build && npx next start -p ${process.env.LIVE_WEB_PORT}`,
		port: Number(process.env.LIVE_WEB_PORT),
		timeout: 240_000,
		env: {
			STOCASH_API_URL: process.env.LIVE_API_URL ?? "",
			PUBLIC_URL: process.env.LIVE_WEB_URL ?? "",
		},
		reuseExistingServer: false,
	},
})
