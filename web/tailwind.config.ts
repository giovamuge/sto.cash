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
					600: "#7c6649", // placeholder, "optional"; 4.5:1 on paper-50 and paper-100
				},
				ink: {
					DEFAULT: "#2b1d12", // text, borders, dark panels
					700: "#5a4a38", // secondary text
					600: "#665641", // uppercase micro-labels; 4.5:1 on paper-200 and honey
				},
				ember: {
					DEFAULT: "#c1502f", // accent, CTA shadow
					600: "#c1442c", // review, destructive
				},
				honey: "#ffc94d", // section headers, hover
				moss: "#4f7a33", // paid, connected; 4.5:1 under paper-50 text
				// Third-party marks, used only to draw that provider's own icon.
				brand: {
					paypal: "#003087",
					revolut: "#191c1f",
					satispay: "#ef373e",
				},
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
			// The smallest text the console may use: uppercase labels and badges.
			fontSize: {
				"2xs": ["11px", "14px"],
				// The console's body size; inputs use it only from `sm` up.
				body: ["13px", "1.5"],
				// No line height of their own: they sit in rows that set it.
				lead: "15px", // values to read at a glance: names, IBANs, links
				callout: "17px",
				"display-xs": "22px",
				"display-sm": "26px",
				display: "30px", // page title
				"display-md": "32px",
				"display-lg": "34px",
				"display-xl": "44px", // the amount on a payment link
			},
			letterSpacing: {
				display: "-0.02em",
				title: "-0.01em",
				badge: "0.02em",
				button: "0.04em",
				label: "0.08em", // uppercase and mono micro-labels
				eyebrow: "0.14em",
				code: "0.4em", // one-time codes, one cell per digit
			},
			// Half steps of the 4px scale that the design uses.
			spacing: {
				0.75: "3px",
				4.5: "18px",
				5.5: "22px",
				6.5: "26px",
				7.5: "30px",
				8.5: "34px",
			},
			borderWidth: { 3: "3px" },
			// tile: a card nested inside a section or card.
			borderRadius: {
				tile: "14px",
				section: "20px",
				card: "24px",
			},
		},
	},
	plugins: [],
}

export default config
