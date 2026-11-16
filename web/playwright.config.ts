import { defineConfig, devices } from "@playwright/test"

const FIXED_NOW = "2026-10-20T10:00:00Z"
// Overridable so parallel checkouts can run e2e side by side.
const MOCK_API_PORT = process.env.E2E_API_PORT ?? "4517"
const WEB_PORT = Number(process.env.E2E_WEB_PORT ?? 4518)

/**
 * Visual and accessibility baseline against a production build and a fixed
 * mock API (e2e/mock-api.mjs). Run `npm run e2e`; after an intended visual
 * change, `npm run e2e -- --update-snapshots` and review the diff.
 */
export default defineConfig({
	testDir: "e2e",
	fullyParallel: true,
	forbidOnly: Boolean(process.env.CI),
	reporter: [["list"], ["html", { open: "never" }]],
	expect: {
		toHaveScreenshot: {
			// 1% let a field's font size halve unnoticed; the build is
			// deterministic on one machine, so the margin only covers antialiasing.
			maxDiffPixelRatio: 0.001,
			animations: "disabled",
		},
	},
	use: {
		baseURL: `http://127.0.0.1:${WEB_PORT}`,
		locale: "it-IT",
		timezoneId: "Europe/Rome",
		reducedMotion: "reduce",
	},
	projects: [
		{
			name: "mobile",
			use: {
				...devices["iPhone 13"],
				defaultBrowserType: "chromium",
			},
		},
		{
			name: "tablet",
			use: { viewport: { width: 768, height: 1024 } },
		},
		{
			name: "desktop",
			use: { viewport: { width: 1280, height: 800 } },
		},
	],
	webServer: [
		{
			command: "node e2e/mock-api.mjs",
			port: Number(MOCK_API_PORT),
			env: { FIXED_NOW, MOCK_API_PORT },
			reuseExistingServer: false,
		},
		{
			command: `npx next build && npx next start -p ${WEB_PORT}`,
			port: WEB_PORT,
			timeout: 240_000,
			env: {
				FIXED_NOW,
				STOCASH_API_URL: `http://127.0.0.1:${MOCK_API_PORT}`,
				NODE_OPTIONS: "--require ./e2e/fixed-clock.js",
			},
			reuseExistingServer: false,
		},
	],
})
