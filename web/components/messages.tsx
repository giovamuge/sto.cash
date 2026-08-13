import { NextIntlClientProvider } from "next-intl"
import { getMessages } from "next-intl/server"

/**
 * Hands the client only the namespaces its forms actually read.
 *
 * next-intl's provider serializes whatever it is given into the HTML, so
 * passing the whole catalog puts every string of the app into every page —
 * including pages with no client component at all. Naming the namespaces
 * keeps that payload proportional to what is really used.
 */
export async function Messages({
	namespaces,
	children,
}: {
	namespaces: string[]
	children: React.ReactNode
}) {
	const all = (await getMessages()) as Record<string, unknown>

	const scoped = Object.fromEntries(
		namespaces
			.filter((name) => name in all)
			.map((name) => [name, all[name]]),
	)

	return (
		<NextIntlClientProvider messages={scoped}>
			{children}
		</NextIntlClientProvider>
	)
}
