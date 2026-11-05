import { Messages } from "@/components/messages"

/** The settings forms read their words in the browser. */
export default function Layout({
	children,
}: {
	children: React.ReactNode
}) {
	return (
		<Messages namespaces={["common", "settings"]}>
			{children}
		</Messages>
	)
}
