import { Messages } from "@/components/messages"

/** The connect flow reads its words in the browser. */
export default function Layout({
	children,
}: {
	children: React.ReactNode
}) {
	return (
		<Messages namespaces={["common", "connect"]}>
			{children}
		</Messages>
	)
}
