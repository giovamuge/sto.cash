import { redirect } from "next/navigation"

/**
 * The console opens on Payments: what Home used to show lives there and in
 * Accounts, so there is no page of its own.
 */
export default function Index() {
	redirect("/payments")
}
