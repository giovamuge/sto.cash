import type { Metadata } from "next"
import { JetBrains_Mono, Space_Grotesk } from "next/font/google"
import { getLocale } from "next-intl/server"

import "./globals.css"

// The message catalog is deliberately NOT provided here. Only the two layouts
// with client forms carry one, and only the namespaces those forms use — so a
// server-rendered page like the payer's ships no translations at all.

// Self-hosted by next/font: no request to Google at runtime, which keeps the
// page working offline and removes a third party from every page load.
const spaceGrotesk = Space_Grotesk({
	subsets: ["latin"],
	weight: ["500", "600", "700"],
	variable: "--font-space-grotesk",
	display: "swap",
})

const jetBrainsMono = JetBrains_Mono({
	subsets: ["latin"],
	weight: ["400", "500", "700", "800"],
	variable: "--font-jetbrains-mono",
	display: "swap",
})

export const metadata: Metadata = {
	title: "sto.cash",
	description:
		"Reconcile bank transfers from the notification emails you already receive.",
}

export default async function RootLayout({
	children,
}: {
	children: React.ReactNode
}) {
	const locale = await getLocale()

	return (
		<html
			lang={locale}
			className={`${spaceGrotesk.variable} ${jetBrainsMono.variable}`}
		>
			<body className="min-h-dvh font-sans">{children}</body>
		</html>
	)
}
