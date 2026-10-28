"use client"

import { RouteError } from "@/components/route-error"

/**
 * Sits inside the console layout, so the sidebar survives a page that threw
 * and every other screen stays one click away.
 */
export default function ErrorPage({ retry }: { retry: () => void }) {
	return (
		<div className="px-6 md:px-8">
			<RouteError retry={retry} home="/payments" />
		</div>
	)
}
