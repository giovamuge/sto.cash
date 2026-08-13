import type { Config } from "tailwindcss"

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
				// Golden Bell — carried over from the Stocash brand file so
				// the two products read as one family.
				"golden-bell": {
					50: "#fefaee",
					100: "#fdf5d7",
					200: "#fbe7ad",
					300: "#f8d579",
					400: "#f4b843",
					500: "#f0a11f",
					600: "#e98a15",
					700: "#bb6713",
					800: "#955117",
					900: "#784416",
					950: "#412109",
				},
			},
			fontFamily: {
				sans: [
					"var(--font-inter)",
					"system-ui",
					"sans-serif",
				],
			},
		},
	},
	plugins: [],
}

export default config
