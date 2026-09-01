import type { Config } from "tailwindcss"

/**
 * The console's palette, taken verbatim from the design. Names describe the
 * material rather than the use, so a token can move between components without
 * its name becoming a lie.
 */
const config: Config = {
	darkMode: ["class"],
	content: [
		"./app/**/*.{ts,tsx}",
		"./components/**/*.{ts,tsx}",
		"./lib/**/*.{ts,tsx}",
	],
	theme: {
		extend: {
			colors: {
				paper: {
					50: "#fffbf3", // card
					100: "#f8f0e2", // page, inputs
					200: "#f1e0c4", // sidebar, table head, inset strips
					300: "#ecdcc0", // row rule
					400: "#ddc7a0", // dashed rule
					500: "#c9b896", // label on dark
					600: "#a9906f", // placeholder
				},
				ink: {
					DEFAULT: "#2b1d12", // text, borders, dark panels
					700: "#5a4a38", // secondary text
					600: "#7a6a55", // uppercase micro-labels
				},
				ember: {
					DEFAULT: "#c1502f", // accent, CTA shadow
					600: "#c1442c", // review, destructive
				},
				honey: "#ffc94d", // section headers, hover
				moss: "#5c8a3d", // paid, connected
			},
			fontFamily: {
				sans: [
					"var(--font-space-grotesk)",
					"ui-sans-serif",
					"sans-serif",
				],
				mono: [
					"var(--font-jetbrains-mono)",
					"ui-monospace",
					"monospace",
				],
			},
			borderWidth: { 3: "3px" },
			borderRadius: { section: "20px", card: "24px" },
		},
	},
	plugins: [],
}

export default config
