import type { Metadata } from "next"
import { Inter } from "next/font/google"
import { getLocale } from "next-intl/server"

import "./globals.css"

// The message catalog is deliberately NOT provided here. Only the two layouts
// with client forms carry one, and only the namespaces those forms use — so a
// server-rendered page like the payer's ships no translations at all.

// Self-hosted by next/font: no request to Google at runtime, which keeps the
// page working offline and removes a third party from every page load.
const inter = Inter({
	subsets: ["latin"],
	variable: "--font-inter",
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
		<html lang={locale} className={inter.variable}>
			<body className="min-h-dvh font-sans">{children}</body>
		</html>
	)
}
