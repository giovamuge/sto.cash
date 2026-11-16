import { redirect } from "next/navigation"

/** The review queue moved under Payments; old links and bookmarks land there. */
export default async function OldReviewPage({
	searchParams,
}: {
	searchParams: Promise<{ cursor?: string }>
}) {
	const { cursor } = await searchParams

	redirect(
		cursor
			? `/payments/review?cursor=${encodeURIComponent(cursor)}`
			: "/payments/review",
	)
}
