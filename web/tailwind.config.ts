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
					50: "#ffffff", // card, sidebar, header
					100: "#f4f3ef", // page
					150: "#f6f3ee", // input fill
					200: "#efede8", // segmented control, inset strips
					250: "#eae8e2", // footer
					300: "#ece7de", // row rule
					400: "#e2dcd1", // input border, dashed rule
					500: "#d9d5cc", // neutral state dot, label on dark
					600: "#6b655c", // placeholder, "optional"; 4.5:1 on paper-50 and paper-100
				},
				ink: {
					DEFAULT: "#111111", // text, borders, shadows
					700: "#4a453e", // labels, footer text
					600: "#6b655c", // secondary text; 5.6:1 on white
				},
				ember: {
					DEFAULT: "#d23f2a", // errors, destructive; 4.6:1 on white
					600: "#b8361f", // review reason text
					dot: "#f05a44", // review dot and count badge (never text)
				},
				focus: "#2563eb", // focus ring; 3:1 or more on white, paper and honey
				"nav-on": "#e3edf7", // the current sidebar item
				honey: "#ffc93c", // primary button, active nav, pending dot
				tangerine: "#ff9a4d", // logo
				violet: "#b9aaff", // avatar
				// Fill: ink text on it. As text on white use moss-700.
				moss: {
					DEFAULT: "#3cc29f", // paid fill, success button
					700: "#167a61", // paid text on white; 5.3:1
				},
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
				body: ["14px", "1.45"],
				meta: ["13px", "1.45"], // secondary lines, field labels
				title: ["16px", "1.3"], // a section's title
				stat: "28px", // a figure in a stat tile
				// No line height of their own: they sit in rows that set it.
				lead: "15px", // values to read at a glance: names, IBANs, links
				callout: "17px",
				"display-xs": "22px",
				"display-sm": "26px",
				display: "30px", // page title
				"display-md": "32px",
				"display-lg": "34px",
				"display-xl": "44px", // the amount on a payment link
				"display-2xl": "48px", // the amount on a payment page
			},
			letterSpacing: {
				display: "-0.03em",
				amount: "-0.035em",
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
			// Every rule is 2px; 1.5px is the hairline between rows.
			borderWidth: { 1.5: "1.5px" },
			ringWidth: { 3: "3px" },
			boxShadow: {
				hard: "4px 4px 0 #111111",
				"hard-lg": "5px 5px 0 #111111",
				"hard-sm": "3px 3px 0 #111111",
				ring: "inset 0 0 0 1.5px #111111",
			},
			// Below this the sidebar gives way to the floating tab bar.
			screens: { nav: "880px" },
			// tile: a card nested inside a section or card.
			borderRadius: {
				row: "9px", // the icon tile of a row
				tile: "12px", // inputs, nested cards
				button: "14px",
				tabbar: "18px",
				section: "20px",
				card: "20px",
			},
		},
	},
	plugins: [],
}

export default config
