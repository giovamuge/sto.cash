import type { Metadata } from "next"
import { JetBrains_Mono, Space_Grotesk } from "next/font/google"
import { getLocale } from "next-intl/server"

import { Messages } from "@/components/messages"

import "./globals.css"

// The message catalog is deliberately NOT provided here, beyond the few strings
// the root error boundary needs: a boundary is a Client Component and cannot
// translate on the server. The layouts with client forms carry their own
// namespaces — so a server-rendered page like the payer's ships almost none.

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
			<body className="min-h-dvh font-sans">
				<Messages namespaces={["routeError"]}>
					{children}
				</Messages>
			</body>
		</html>
	)
}
