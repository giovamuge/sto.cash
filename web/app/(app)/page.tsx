import { redirect } from "next/navigation"

/**
 * The console has no dashboard: payments are the product, so the ledger is the
 * front page and the sidebar carries the counts a dashboard would have shown.
 */
export default function IndexPage() {
	redirect("/payments")
}
