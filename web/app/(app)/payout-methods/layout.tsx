import { Messages } from "@/components/messages"

/** The account forms (here and on an account's page) read their words in the browser. */
export default function Layout({
	children,
}: {
	children: React.ReactNode
}) {
	return (
		<Messages namespaces={["common", "payoutMethods", "account"]}>
			{children}
		</Messages>
	)
}
