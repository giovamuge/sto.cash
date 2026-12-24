import { Messages } from "@/components/messages"

/** The link form, and the account form it offers first, read their words in the browser. */
export default function Layout({
	children,
}: {
	children: React.ReactNode
}) {
	return (
		<Messages
			namespaces={["common", "link", "payoutMethods", "codes"]}
		>
			{children}
		</Messages>
	)
}
