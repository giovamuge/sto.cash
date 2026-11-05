import { Messages } from "@/components/messages"

/** The request form reads its words in the browser. */
export default function Layout({
	children,
}: {
	children: React.ReactNode
}) {
	return (
		<Messages namespaces={["common", "request"]}>
			{children}
		</Messages>
	)
}
